using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Exercise real generated crops with the player's hit volume and the optimizers active.
public static class XunjuuCornPassageValidation
{
    const string Key="Xunjuu.CornPassageValidation";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [InitializeOnLoadMethod]static void Subscribe(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))Test();
        if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Key+".done",false))
        {SessionState.SetBool(Key+".done",false);if(Application.isBatchMode)EditorApplication.Exit(SessionState.GetInt(Key+".code",1));}
    }
    static async void Test()
    {
        int code=1;
        try
        {
            Directory.CreateDirectory("output/corn-review-20261101");
            var director=UnityEngine.Object.FindFirstObjectByType<DyanatroGameDirector>();
            float end=Time.realtimeSinceStartup+60;
            while(Time.realtimeSinceStartup<end&&XunjuuSettlementPlan.Fields.Count==0)await Task.Delay(100);
            var crops=UnityEngine.Object.FindObjectsByType<XunjuuCrop>(FindObjectsSortMode.None);
            Check(crops.Length>20,"Generated milpas missing");
            director.BeginGameForValidation();
            for(int i=0;i<100&&!director.IsGameplayHudVisible;i++)
            {
                if(director.IsIntroVideoVisible)director.SkipIntroForValidation();
                if(director.IsTimelinePrologueVisible)director.SkipTimelineForValidation();
                await Task.Delay(100);
            }
            director.GetComponent<XunjuuOpeningJourney>()?.FinishTutorial();
            var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            player.enabled=false;var body=player.GetComponent<Rigidbody>();body.isKinematic=true;
            var crop=crops.OrderBy(c=>c.transform.localScale.y).First();
            var shape=crop.GetComponent<Collider>();var visual=crop.GetComponent<SpriteRenderer>();
            typeof(PlayerController).GetField("moveDirection",Private).SetValue(player,Vector3.right);
            Vector3 original=crop.transform.position;
            var playerShape=player.GetComponent<Collider>();
            Vector3 at=original-Vector3.right*(playerShape.bounds.extents.x+.6f);
            at.y=original.y+player.transform.position.y-playerShape.bounds.min.y+.03f;
            player.transform.position=at;body.position=at;Physics.SyncTransforms();
            var policy=UnityEngine.Object.FindFirstObjectByType<XunjuuSceneVisualPolicy>();policy.Refresh();
            foreach(var optimizer in UnityEngine.Object.FindObjectsByType<XunjuuLevelOptimizer>(FindObjectsSortMode.None))
            {optimizer.InvalidateObjectCache();optimizer.RefreshObjects();}
            await Task.Delay(1500);Physics.SyncTransforms();
            Check(!XunjuuSceneVisualPolicy.IsSoftDecoration(crop.transform),"Corn classified as decoration");
            Check(shape.enabled&&!shape.isTrigger,"Optimizer removed solid crop collision");
            Check(shape.bounds.size.y>=1.25f,"Generated crop collision too short for a player hit");
            // Use the real query rather than invoking the crop directly.
            var hit=typeof(PlayerController).GetMethod("DetectEnemies",Private);
            Check((bool)hit.Invoke(player,null),"Player's basic attack cannot reach the maize");
            Check(crop.State==XunjuuCrop.CropState.Ready,"First hit removed maize prematurely");
            Check((bool)hit.Invoke(player,null),"Second basic hit missed");
            Check(crop.State==XunjuuCrop.CropState.Empty&&shape.isTrigger&&!visual.enabled,"Two hits did not open a passage");
            Check(crop.transform.position==original,"Hit feedback moved the stalk/collider");

            // Cross the cleared row with the actual player's sphere, ignoring other stalks.
            int layer=crop.gameObject.layer;crop.gameObject.layer=31;Physics.SyncTransforms();
            bool CrossBlocked()=>Physics.SphereCast(original+Vector3.up*1.3f-Vector3.right*3,
                playerShape.bounds.extents.x,Vector3.right,out _,6,1<<31,QueryTriggerInteraction.Ignore);
            Check(!CrossBlocked(),"Harvested stalk still blocks movement");
            at.x=original.x;at.z=original.z;player.transform.position=at;body.position=at;Physics.SyncTransforms();
            crop.Plant();Check(crop.State==XunjuuCrop.CropState.Empty,"Manual planting traps the player");
            typeof(XunjuuCrop).GetField("regrowDelay",Private).SetValue(crop,.05f);
            crop.StopAllCoroutines();
            var regrow=(System.Collections.IEnumerator)typeof(XunjuuCrop).GetMethod("Regrow",Private).Invoke(crop,null);
            crop.StartCoroutine(regrow);await Task.Delay(750);
            Check(crop.State==XunjuuCrop.CropState.Empty,"Automatic regrowth traps the player");
            at.x-=5;player.transform.position=at;body.position=at;Physics.SyncTransforms();await Task.Delay(750);
            Check(crop.State==XunjuuCrop.CropState.Growing&&!shape.isTrigger,"Regrowth did not restore a solid stalk after clearing");
            Physics.SyncTransforms();Check(CrossBlocked(),"Growing maize does not block the real player's width");
            crop.ReceiveHit(1,player.gameObject);Check(crop.State==XunjuuCrop.CropState.Growing,"Young stalk clears before two hits");
            crop.ReceiveHit(1,player.gameObject);Physics.SyncTransforms();
            Check(crop.State==XunjuuCrop.CropState.Empty&&shape.isTrigger&&!CrossBlocked(),"Young maize cannot be cleared to reopen a passage");
            crop.SetReady();crop.gameObject.layer=layer;
            // Attack must stop horizontal sliding while preserving a jump's vertical speed.
            body.isKinematic=false;body.useGravity=false;body.linearVelocity=new Vector3(3,2,4);
            typeof(PlayerController).GetField("isAttacking",Private).SetValue(player,true);
            typeof(PlayerController).GetMethod("FixedUpdate",Private).Invoke(player,null);
            Check(Mathf.Abs(body.linearVelocity.x)+Mathf.Abs(body.linearVelocity.z)<.001f&&Mathf.Abs(body.linearVelocity.y-2)<.001f,"Attack slides or cancels jump velocity");
            body.linearVelocity=Vector3.zero;body.isKinematic=true;
            typeof(PlayerController).GetField("isAttacking",Private).SetValue(player,false);
            File.WriteAllText("output/corn-review-20261101/result.txt","PASS: generated maize stays solid after optimization; two real player hits open a passage; no position drift; occupied passage defers manual and automatic regrowth; clear passage restores collision; attack preserves vertical motion without sliding.\n");
            Debug.Log("[CORN INTEGRATION PASS]");code=0;
        }
        catch(Exception e){Debug.LogException(e);}
        finally
        {
            Time.timeScale=1;SessionState.SetBool(Key,false);SessionState.SetInt(Key+".code",code);SessionState.SetBool(Key+".done",true);EditorApplication.ExitPlaymode();
        }
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
}
