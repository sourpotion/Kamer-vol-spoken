using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static class LockAndClothSimulation
{
    [MenuItem("Tools/VR/Test breaker lock and linen cut", true)]
    static bool Available() => Application.isPlaying && Object.FindAnyObjectByType<BreakerKey>();

    [MenuItem("Tools/VR/Test breaker lock and linen cut")]
    public static void Run()
    {
        var key=Object.FindAnyObjectByType<BreakerKey>();
        key.StartCoroutine(Exercise(key));
    }

    static void Check(bool success,string operation)
    {
        if(!success) throw new InvalidOperationException("Interaction check failed: "+operation);
        Debug.Log("Interaction check passed: "+operation);
    }
    static IEnumerator Settle()
    {
        yield return new WaitForFixedUpdate();
        yield return null;
        yield return null;
    }
    static IEnumerator Exercise(BreakerKey key)
    {
        var door=Object.FindAnyObjectByType<BreakerDoor>();
        var blade=Object.FindAnyObjectByType<CleaverBlade>();
        var linen=Object.FindAnyObjectByType<LinenCutTarget>();
        var hand=new GameObject("Test grip");
        var touch=hand.AddComponent<SphereCollider>();touch.radius=.015f;touch.isTrigger=true;
        var body=hand.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        var grip=hand.AddComponent<XRDirectInteractor>();
        var socket=door.socket;
        try
        {
            yield return Settle();
            hand.transform.position=door.handle.transform.position;
            grip.StartManualInteraction((IXRSelectInteractable)door.handle);
            yield return Settle();
            hand.transform.position+=door.transform.forward*.45f;
            yield return Settle();
            Check(door.handle.isSelected && door.Opening==0 && !door.Unlocked,"locked handle stays closed");
            grip.EndManualInteraction();
            hand.transform.SetPositionAndRotation(key.transform.position,key.transform.rotation);
            grip.StartManualInteraction((IXRSelectInteractable)key);
            yield return Settle();
            Check(key.isSelected,"key pickup");
            grip.EndManualInteraction();
            yield return Settle();
            Check(!key.isSelected && !key.GetComponent<Rigidbody>().isKinematic,"key drop");
            hand.transform.SetPositionAndRotation(key.transform.position,key.transform.rotation);
            grip.StartManualInteraction((IXRSelectInteractable)key);
            yield return Settle();
            hand.transform.rotation=socket.rotation;
            yield return Settle();
            hand.transform.position+=socket.position+socket.right*.09f-socket.forward*.012f-key.tip.position;
            yield return Settle();
            hand.transform.position+=socket.forward*.024f-socket.right*.18f;
            yield return Settle();
            Check(!key.Seated,"sideways pass rejected");
            hand.transform.position+=socket.position-socket.forward*.075f-key.tip.position;
            yield return Settle();
            hand.transform.position+=socket.forward*.086f;
            yield return Settle();
            Check(key.Seated && !door.Unlocked,"front insertion without unlocking");
            grip.EndManualInteraction();
            yield return Settle();
            Check(key.Seated && key.GetComponent<Rigidbody>().isKinematic && Vector3.Distance(key.tip.position,socket.position)<.004f,"released key remains seated");
            hand.transform.SetPositionAndRotation(key.attachTransform.position,key.attachTransform.rotation);
            grip.StartManualInteraction((IXRSelectInteractable)key);
            yield return Settle();
            hand.transform.rotation*=Quaternion.AngleAxis(-15,Vector3.forward);
            yield return Settle();
            Check(!door.Unlocked,"small turn rejected");
            hand.transform.position-=socket.forward*.15f;
            yield return Settle();
            Check(!key.Seated && !door.Unlocked,"early withdrawal leaves door locked");
            hand.transform.rotation=socket.rotation;
            yield return Settle();
            hand.transform.position+=socket.position-socket.forward*.075f-key.tip.position;
            yield return Settle();
            hand.transform.position+=socket.forward*.086f;
            yield return Settle();
            Check(key.Seated,"reinsertion");
            hand.transform.rotation*=Quaternion.AngleAxis(30,Vector3.forward);
            yield return Settle();
            Check(!door.Unlocked,"wrong direction rejected");
            hand.transform.rotation*=Quaternion.AngleAxis(-105,Vector3.forward);
            yield return Settle();
            Check(door.Unlocked,"clockwise wrist turn unlocks");
            hand.transform.position-=socket.forward*.16f;
            yield return Settle();
            grip.EndManualInteraction();
            yield return Settle();
            Check(!key.Seated && door.Unlocked && !key.GetComponent<Rigidbody>().isKinematic,"unlocked latch persists after withdrawal and drop");
            hand.transform.position=door.handle.transform.position;
            grip.StartManualInteraction((IXRSelectInteractable)door.handle);
            yield return Settle();
            hand.transform.RotateAround(door.hinge.position,Vector3.up,-55);
            yield return Settle();
            Check(door.Opening>40,"handle swings hinged leaf");
            grip.EndManualInteraction();
            var center=linen.cloth.bounds.center;
            var rb=blade.GetComponent<Rigidbody>();
            rb.position=center; rb.linearVelocity=Vector3.down*2;
            yield return Settle();
            Check(!linen.Cut,"unheld blade rejected");
            rb.linearVelocity=Vector3.zero;
            rb.angularVelocity=Vector3.zero;
            blade.transform.SetPositionAndRotation(center+Vector3.up*.15f-Vector3.right*.18f,Quaternion.identity);
            hand.transform.SetPositionAndRotation(blade.transform.position,Quaternion.identity);
            Physics.SyncTransforms();
            grip.StartManualInteraction((IXRSelectInteractable)blade.grip);
            yield return Settle();
            Check(blade.grip.isSelected,"cleaver pickup after drop");
            // Blade is offset forward from the handle. Sweep the handle along the cloth.
            hand.transform.position+=Vector3.right*.18f;
            yield return Settle();
            Check(!linen.Cut,"handle-only contact rejected");
            grip.EndManualInteraction();
            yield return Settle();
            rb.isKinematic=true;
            blade.transform.rotation=Quaternion.identity;
            blade.transform.position+=center-blade.heel.position+Vector3.up*.18f;
            hand.transform.SetPositionAndRotation(blade.grip.attachTransform.position,blade.grip.attachTransform.rotation);
            Physics.SyncTransforms();
            rb.isKinematic=false;
            grip.StartManualInteraction((IXRSelectInteractable)blade.grip);
            yield return Settle();
            for(int i=0;i<8;i++){hand.transform.position-=Vector3.up*.08f*Time.deltaTime;yield return null;}
            Check(!linen.Cut,"slow blade contact rejected");
            // Drive the gripped edge down along the plane over multiple frames.
            for(int i=0;i<8 && !linen.Cut;i++){hand.transform.position-=Vector3.up*Mathf.Min(.18f,2.8f*Time.deltaTime);yield return null;}
            yield return Settle();
            Check(linen.Cut && !linen.cloth.enabled && !linen.blockers[0].enabled,"held slicing stroke removes cloth and collider");
            Check(!linen.TryCut(center,Vector3.up*3,.85f),"second cut ignored");
            hand.transform.position+=Vector3.right*.9f;
            yield return Settle();
            // In Main Scene the linen now guards a solid door. Swing it clear first.
            foreach (var passage in Object.FindObjectsByType<SwingDoor>(FindObjectsSortMode.None))
            {
                if (passage.barrier != linen) continue;
                for (int i = 0; i < 10 && Mathf.Abs(passage.Angle) < 88; ++i)
                {
                    var point = passage.transform.TransformPoint(passage.leaf.center);
                    var normal = passage.frontGrip.forward;
                    SwingDoor.Push(point - normal * .08f, point + normal * .01f);
                    Physics.SyncTransforms();
                }
                Check(Mathf.Abs(passage.Angle) >= 88, "cut frees swinging door");
            }
            Physics.SyncTransforms();
            var feet=new Vector3(center.x,7.65f,center.z-.6f);
            Check(!Physics.CapsuleCast(feet+Vector3.up*.31f,feet+Vector3.up*1.45f,.24f,Vector3.forward,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"player-sized capsule clears opened doorway");
            Debug.Log("Lock and cloth simulation completed.");
        }
        finally
        {
            if(grip && grip.isPerformingManualInteraction) grip.EndManualInteraction();
            Object.Destroy(hand);
        }
    }
}
