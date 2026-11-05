using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class XunjuuNarrativeFlowValidation
{
    const string Key="Xunjuu.NarrativeFlowValidation",Output="output/narrative-flow-20261103";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [InitializeOnLoadMethod]static void Subscribe(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run(){Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))Test();
        if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Key+".done",false))
        {SessionState.SetBool(Key+".done",false);if(Application.isBatchMode)EditorApplication.Exit(SessionState.GetInt(Key+".code",1));}
    }
    static async void Test()
    {
        int code=1;var saved=new Dictionary<string,(bool existed,int value)>();
        foreach(var e in XunjuuFaunaCatalog.Entries){string key="xunjuu.fauna.capturada."+e.Id;saved[key]=(PlayerPrefs.HasKey(key),PlayerPrefs.GetInt(key));}
        foreach(var e in XunjuuMedicinalPlantCatalog.Entries){string key=XunjuuMedicinalPlantCatalog.SavePrefix+e.Id;saved[key]=(PlayerPrefs.HasKey(key),PlayerPrefs.GetInt(key));}
        try
        {
            var director=UnityEngine.Object.FindFirstObjectByType<DyanatroGameDirector>();
            await Until(()=>director.IsWorldReady,"World preparation did not finish",60);
            director.BeginGameForValidation();
            await Until(()=>director.IsTimelinePrologueVisible,"Opening story missing");director.SkipTimelineForValidation();
            await Until(()=>director.IsGameplayHudVisible,"Opening did not restore gameplay");
            var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var opening=director.GetComponent<XunjuuOpeningJourney>();
            var morral=player.GetComponent<XunjuuInventoryUI>();
            typeof(XunjuuOpeningJourney).GetField("stage",Private).SetValue(opening,3);
            typeof(XunjuuOpeningJourney).GetMethod("ShowStep",Private).Invoke(opening,null);
            morral.SetVisible(true);Check(Time.timeScale==0,"Morral failed to pause");
            await Until(()=>!opening.TutorialActive,"Morral tutorial remains blocked while paused");
            Check(morral.IsPanelOpen,"Tutorial closed the morral unexpectedly");morral.SetVisible(false);
            Check(Time.timeScale>0,"Tutorial did not resume");
            var inventory=player.GetComponent<XunjuuInventory>();
            var mission=UnityEngine.Object.FindFirstObjectByType<XunjuuLevel2KillMission>();
            Check(mission.CurrentPhase==XunjuuLevel2KillMission.MissionPhase.Locked&&!player.HasOrbitalWeapon(),"Opening advanced missions or granted weapon");
            foreach(var flower in UnityEngine.Object.FindObjectsByType<MazahuaWordCollectible>(FindObjectsSortMode.None))
                flower.SendMessage("OnTriggerEnter",player.GetComponent<Collider>());
            Check(inventory.Items.Count(s=>s.Kind==XunjuuItemCatalog.ItemKind.MemoryFlower)==5,"Five memory items missing");
            Check(mission.IsAnimalPhase&&!player.HasOrbitalWeapon(),"Flowers did not lead to peaceful fauna phase");
            var notice=director.GetComponent<XunjuuMissionNotice>();Check(notice.SpanishText==XunjuuNarrative.FlowersComplete,"Flower story differs from the authored route");ValidateMissionText(mission);
            foreach(var animal in UnityEngine.Object.FindObjectsByType<XunjuuAnimalCapture>(FindObjectsSortMode.None).Where(a=>a.IsAvailable).ToArray())animal.Capture();
            Check(mission.DefeatedAnimals==6&&mission.CurrentPhase==XunjuuLevel2KillMission.MissionPhase.Herbal,"Fauna did not lead to the garden");
            Check(notice.SpanishText==XunjuuNarrative.FaunaComplete,"Garden transition lost the story");ValidateMissionText(mission);
            await Until(()=>UnityEngine.Object.FindObjectsByType<XunjuuMedicinalPlant>(FindObjectsSortMode.None).Count(p=>p.IsAvailable&&p.Entry.Id=="manzanilla")>=2&&
                UnityEngine.Object.FindObjectsByType<XunjuuMedicinalPlant>(FindObjectsSortMode.None).Any(p=>p.IsAvailable&&p.Entry.Id=="hierbabuena"),"Garden ingredients did not become available");
            XunjuuHerbalLearningValidation.PrepareForCombat(player,director);
            Check(mission.IsEnemyPhase&&player.HasOrbitalWeapon()&&!player.HasOrbitalAttackUnlocked(),"Preparation reward or phase incorrect");
            Check(notice.SpanishText==XunjuuNarrative.PreparationComplete,"Preparation transition inconsistent");ValidateMissionText(mission);

            var enemies=(GameObject)typeof(XunjuuLevel2KillMission).GetField("enemyGroupRoot",Private).GetValue(mission);
            foreach(var enemy in enemies.GetComponentsInChildren<EnemyHealth>())enemy.TakeDamage(100000);
            foreach(var enemy in enemies.GetComponentsInChildren<EnemyFireBreath>())enemy.TakeDamage(100000);
            await Until(()=>mission.CurrentPhase==XunjuuLevel2KillMission.MissionPhase.Boss,"Five enemy defeats did not unlock the final encounter");
            Check(mission.DefeatedEnemies==5&&player.HasOrbitalAttackUnlocked(),"Final encounter starts without the earned ability");
            Check(notice.SpanishText==XunjuuNarrative.ShadowsComplete,"Final encounter transition inconsistent");ValidateMissionText(mission);
            var crafting=player.GetComponent<XunjuuHerbalCrafting>();player.SetHealth(player.GetMaxHealth()-40);
            Check(crafting.TryUseRemedy(),"Crafted infusion unavailable");
            await Until(()=>!crafting.IsRecovering,"Recovery did not finish");
            director.GetComponent<XunjuuHerbalLearningMission>().RefreshProgress();
            Check(crafting.TotalRecovered==40&&inventory.Items.Count(s=>s.Kind==XunjuuItemCatalog.ItemKind.MemoryFlower)==5,"Recovery amount or memory preservation incorrect");

            typeof(DyanatroGameDirector).GetField("ludotecaCompletionDelay",Private).SetValue(director,.25f);
            var boss=UnityEngine.Object.FindFirstObjectByType<XunjuuBossNivel1>();Check(boss!=null,"Final boss missing");boss.TakeDamage(boss.MaxHealth+1);
            Check(mission.Completed&&notice.SpanishText==XunjuuNarrative.RouteComplete,"Final boss did not complete the authored route");ValidateMissionText(mission);
            morral.SetVisible(true);await Task.Delay(700);
            Check(!director.IsEpilogueVisible&&!director.IsLudotecaOpen,"Ending interrupted an open morral");
            morral.SetVisible(false);await Until(()=>director.IsEpilogueVisible,"Ending missing after the final encounter");
            var story=UnityEngine.Object.FindFirstObjectByType<XunjuuIllustratedPrologue>();story.SetAutoAdvance(false);
            Check(story.IsEpilogue&&story.PageCount==3&&!player.enabled&&!director.IsGameplayHudVisible,"Ending is not an isolated three-page story");
            var canvas=story.GetComponentInParent<Canvas>();
            for(int page=0;page<3;page++)
            {
                await Until(()=>story.CurrentPage==page&&story.CanAdvance,"Ending navigation failed");
                Canvas.ForceUpdateCanvases();
                foreach(var group in story.GetComponentsInChildren<CanvasGroup>().Where(g=>g.name.StartsWith("Pagina_Relato_")&&g.alpha>.99f))
                    foreach(var text in group.GetComponentsInChildren<Text>())Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Ending text clipped: "+text.name);
                await XunjuuSettlementValidation.CaptureCanvas(canvas,Output+"/epilogo-"+(page+1)+".png");
                story.Next();
            }
            await Until(()=>!director.IsInPrologue&&director.IsLudotecaOpen,"Ending did not hand off to the ludoteca");
            var browser=UnityEngine.Object.FindFirstObjectByType<XunjuuLudotecaBrowser>();browser.Close();
            await Until(()=>director.IsGameplayHudVisible,"Closing the ludoteca did not restore the completed game");
            // Exercise the same ending skip path without repeating combat.
            director.StartCoroutine((IEnumerator)typeof(DyanatroGameDirector).GetMethod("OpenLudotecaAfterDelay",Private).Invoke(director,null));
            await Until(()=>director.IsEpilogueVisible,"Ending replay not available for skip check");
            director.SkipTimelineForValidation();await Until(()=>director.IsLudotecaOpen&&!director.IsInPrologue,"Skipping ending leaves control locked");
            File.WriteAllText(Output+"/result.txt","PASS: paused morral tutorial; five real flower triggers; six peaceful captures; plant identification and crafting; five actual enemy damage/death events; earned orbital ability; 40 health recovery with memory items preserved; actual boss defeat; ending waits for morral; three illustrated ending pages; full ending and skip hand off to ludoteca; completed gameplay resumes.\n");
            Debug.Log("[NARRATIVE FLOW PASS]");code=0;
        }
        catch(Exception e){File.WriteAllText(Output+"/result.txt","FAIL: "+e);Debug.LogException(e);}
        finally
        {
            foreach(var pair in saved){if(pair.Value.existed)PlayerPrefs.SetInt(pair.Key,pair.Value.value);else PlayerPrefs.DeleteKey(pair.Key);}PlayerPrefs.Save();
            Time.timeScale=1;SessionState.SetBool(Key,false);SessionState.SetInt(Key+".code",code);SessionState.SetBool(Key+".done",true);EditorApplication.ExitPlaymode();
        }
    }
    static void ValidateMissionText(XunjuuLevel2KillMission mission)
    {
        Canvas.ForceUpdateCanvases();
        foreach(var text in mission.GetComponentsInChildren<XunjuuQuestCard>().SelectMany(c=>c.GetComponentsInChildren<Text>()))
            Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Mission text clipped: "+text.name);
        var notice=UnityEngine.Object.FindFirstObjectByType<XunjuuMissionNotice>();
        foreach(var text in notice.GetComponentsInChildren<Text>())Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Notice text clipped: "+text.name);
    }
    static async Task Until(Func<bool> ready,string message,float seconds=15)
    {float end=Time.realtimeSinceStartup+seconds;while(!ready()&&Time.realtimeSinceStartup<end)await Task.Delay(60);Check(ready(),message);}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
}
