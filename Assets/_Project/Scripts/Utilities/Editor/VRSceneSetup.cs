using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using Unity.XR.CoreUtils;

public static class VRSceneSetup
{
    static Material Material(string name, Color color)
    {
        string path="Assets/VRPrototype/Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        mat.SetColor("_BaseColor",color);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }
    static Transform Part(Transform parent,string name,PrimitiveType shape,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localScale=scale;
        var renderer=go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
    public static void Apply()
    {
        Directory.CreateDirectory("Assets/VRPrototype/Materials");
        AssetDatabase.Refresh();
        var handMaterial=Material("Hand",new Color(.45f,.68f,.74f));
        var caseMaterial=Material("Watch case",new Color(.10f,.13f,.17f));
        var floorMaterial=Material("Floor",new Color(.29f,.34f,.39f));
        var obstacleMaterial=Material("Obstacle",new Color(.70f,.43f,.21f));
        const string rigPath="Assets/VRPrototype/Prefabs/Player rig.prefab";
        var rig=PrefabUtility.LoadPrefabContents(rigPath);
        try
        {
            var origin=rig.GetComponent<XROrigin>();
            foreach(var side in new[]{"Left","Right"})
            {
                var all=rig.GetComponentsInChildren<Transform>(true);
                var controller=all.First(t=>t.name==side+" Controller");
                var model=controller.GetComponentsInChildren<Transform>(true).First(t=>t.name==side+" Controller Visual");
                model.gameObject.SetActive(false);
                if (!controller.Find("Controller shell"))
                    Part(controller,"Controller shell",PrimitiveType.Capsule,new Vector3(.045f,.057f,.045f),handMaterial).localRotation=Quaternion.Euler(58,0,0);
                var hand=all.First(t=>t.name==side+" Hand");
                if(hand.GetComponentInChildren<TrackedHandVisuals>(true)) continue;

                var visual=new GameObject("Hand markers");
                visual.transform.SetParent(hand,false);
                var markers=visual.AddComponent<TrackedHandVisuals>();
                markers.left=side=="Left";
                markers.trackingSpace=origin.CameraFloorOffsetObject.transform;
                markers.palm=Part(visual.transform,"Palm",PrimitiveType.Cube,new Vector3(.066f,.022f,.07f),handMaterial);
                var tips=new[]{"Thumb","Index","Middle","Ring","Little"}.Select(n=>Part(visual.transform,n,PrimitiveType.Sphere,Vector3.one*.015f,handMaterial)).ToArray();
                markers.thumb=tips[0]; markers.index=tips[1]; markers.middle=tips[2]; markers.ring=tips[3]; markers.little=tips[4];
            }
            PrefabUtility.SaveAsPrefabAsset(rig,rigPath);
        }
        finally {PrefabUtility.UnloadPrefabContents(rig);}
        const string watchPath="Assets/VRPrototype/Prefabs/Smartwatch.prefab";
        var watch=PrefabUtility.LoadPrefabContents(watchPath);
        foreach(var mesh in watch.GetComponentsInChildren<MeshRenderer>()) mesh.sharedMaterial=caseMaterial;
        PrefabUtility.SaveAsPrefabAsset(watch,watchPath);
        PrefabUtility.UnloadPrefabContents(watch);
        foreach(var name in new[]{"Main Scene","Main Menu"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+name+".unity");
            GameObject.Find("Walkable floor").GetComponent<MeshRenderer>().sharedMaterial=floorMaterial;
            var obstacle=GameObject.Find("Obstacle");
            if(obstacle) obstacle.GetComponent<MeshRenderer>().sharedMaterial=obstacleMaterial;
            var session=Object.FindAnyObjectByType<GameSessionManager>();
            var providers=session.vignette.locomotionVignetteProviders;
            if (!providers.Any(p=>p.locomotionProvider==session.turn))
            {
                providers.Add(new UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort.LocomotionVignetteProvider
                    {locomotionProvider=session.turn,enabled=true});
                PrefabUtility.RecordPrefabInstancePropertyModifications(session.vignette);
            }
            var area=Object.FindAnyObjectByType<WalkableTeleportArea>();
            if(area) area.teleportationProvider=area.session.teleport;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.productName="Kamer vol spoken";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.kamervolspoken.prototype");
        var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        var rate=xr.GetFeature<QuestRefreshRateFeature>();
        if(rate) {rate.enabled=true; EditorUtility.SetDirty(rate);}
        AssetDatabase.SaveAssets();
    }
}