using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;
public sealed partial class Calibration {
 Behaviour conversation,pcScreen;
 Type responseType;
 bool dialogue,choices,pcOpen,contextError;
 static bool Flag(object o,string key)=>o!=null&&AccessTools.Property(o.GetType(),key)?.GetValue(o,null) is bool b&&b;
 void InstallContext(){
  Hook("Restory.UI.Presenters.ToDoList.GUI_ToDoList","ResolveOnEnter","AllowNoteHover",true);
  Hook("Restory.UI.Presenters.ToDoList.GUI_ToDoList","ResolveOnExit","AllowNoteHover",true);
  Hook("Restory.UI.Presenters.RegularPayment.GUI_RegularPayment","Show","BillShown");const string d="Restory.UserInterface.Dialogue.";
  responseType=AccessTools.TypeByName(d+"GUI_RestoryDialogueResponseButton");
  Hook(d+"GUI_RestoryDialoguePanelInput","OnEnable","DialogueReady");
  Hook(d+"GUI_RestoryDialoguePanelInput","OnDisable","DialogueGone");
  Hook("Restory.UI.Presenters.GUI_PcWindowsXpScreen","Show","PcReady");
  Hook("Restory.UI.Presenters.ToDoList.GUI_ToDoList","OnEnable","NoteReady");
  Hook("Restory.UI.Presenters.ToDoList.GUI_ToDoList","OnDisable","NoteGone");
 }
 static void DialogueReady(object __instance){if(self)self.conversation=__instance as Behaviour;}
 static void DialogueGone(object __instance){if(self&&ReferenceEquals(self.conversation,__instance))self.conversation=null;}
 static void PcReady(object __instance){if(self)self.pcScreen=__instance as Behaviour;}
 void Context(Hand l,Hand r,bool blocked){
  dialogue=choices=pcOpen=false;
  if(contextError)return;
  try{
   pcOpen=pcScreen&&Flag(pcScreen,"IsVisible");
   if(!conversation||!conversation.isActiveAndEnabled||!Flag(Field(conversation,"dialogueUI"),"isOpen"))return;
   dialogue=true;
   if(blocked||paused||mainScreen||!UseHands||mouseOnly||heldByVr||pcOpen)return;
   var menu=Field(conversation,"menuPanel") as Behaviour;
   if(menu&&menu.isActiveAndEnabled&&Flag(menu,"isOpen")){
    var buttons=AccessTools.Property(menu.GetType(),"instantiatedButtons")?.GetValue(menu,null) as IList;
    choices=buttons==null||buttons.Count!=1;
    if(choices)return;
   }
   if((l.pressed&&!down[0])||(r.pressed&&!down[1])){
    Logger.LogInfo("VR dialogue continue");
    InvokeButton(AccessTools.Method(conversation.GetType(),"ResolveMouseClicked"),conversation);
   }
  }catch(Exception e){contextError=true;Logger.LogWarning("Conversation / PC: "+e);}
 }
}

