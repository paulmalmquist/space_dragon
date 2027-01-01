#if PEOPLE
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Isolated virtual keyboard. Use the exact PlayerFrame path and edge
        // detection, without sending native events to any other application.
        IEnumerator Exercise()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var end=new WaitForEndOfFrame();
            var held=new KeyboardState(Key.W);
            float atPause=0;
            try
            {
                for(int i=0;i<330;i++)
                {
                    KeyboardState keys=i<54?held:i<72?new KeyboardState(Key.Tab):
                        i<100?new KeyboardState(Key.W,Key.LeftShift):
                        i==100||i==120?new KeyboardState(Key.P):i<136?held:
                        i==140?new KeyboardState(Key.R):
                        i==155||i==287?new KeyboardState(Key.F):
                        i==210?new KeyboardState(Key.C):i>=156&&i<261?held:
                        i==310?new KeyboardState(Key.Space):new KeyboardState();
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    PlayerFrame(keyboard,1f/30);
                    yield return end;
                    if(i==45) Verify(pair.Distance>StartAt+.5f,"Walk");
                    if(i==70) Verify(pair.LeadLyla,"Hold Tab for one swap");
                    if(i==95) Verify(pair.Speed>1.7f,"Shift run");
                    if(i==100)atPause=pair.Distance;
                    if(i==119)Verify(halted && pair.Distance==atPause,"Pause holds");
                    if(i==137)Verify(!halted && pair.Distance>atPause,"Resume");
                    if(i==140)Verify(Mathf.Abs(pair.Distance-StartAt)<.01f,"Reset");
                    if(i==205)Verify(driving && cabin && session.State.routeS>31,"Cabin throttle");
                    if(i==245)Verify(driving && !cabin,"Chase");
                    if(i==321)Verify(!driving&&!pair.LeadLyla,"Walk again and switch");
                    if(i==45||i==93||i==205||i==245||i==321)Still("input"+i);
                }
                Debug.Log("SIDEWALK keyboard checks passed");
            }
            finally {InputSystem.RemoveDevice(keyboard);}
        }
    }
}
#endif
