using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.Dogfight
{
    // Crew ownership is limited to the cabin. This visual cast never creates
    // parties, attacks, repairs, charges or additional playable characters.
    internal sealed class CabinCrew : System.IDisposable
    {
        readonly Operator[] people=new Operator[CrewPost.Posts.Length];
        readonly CabinHandShadow shadows;
        public int Count { get; private set; }

        public CabinCrew(Transform parent)
        {
            for (int i=0;i<people.Length;i++) people[i]=new Operator(parent,i);
            shadows=new CabinHandShadow(parent);
            // Prepare skinning, IK and the contact texture while the cabin is
            // inactive. The first frame of the camera change is time-sensitive.
            shadows.Begin();
            foreach (var person in people)
            {
                person.Prepare();
                person.Cast(shadows);
            }
            shadows.Present();
        }

        public void Tick(DogfightEncounter game,Vector3 eye,bool atShield,float dt,float clock,bool reduced)
        {
            Count=0;
            shadows.Begin();
            for (int i=0;i<people.Length;i++)
            {
                var post=CrewPost.Posts[i];
                bool hidden=post.Standing && (atShield || game.Shield.Role==MariaRole.Absent);
                float value=game.Tactics.GetHealth(post.Health);
                if (!people[i].Show(!hidden,eye,dt,clock,game.Shield.AugmentLeft,game.CabinHit,value,reduced)) continue;
                people[i].Cast(shadows);
                Count++;
            }
            shadows.Present();
        }

        public void Dispose()
        {
            foreach (var person in people) person.Dispose();
            shadows.Dispose();
        }

        sealed class Operator
        {
            readonly Transform room;
            readonly CabinActor actor;
            readonly CrewDisplay panel;
            readonly CrewPost post;
            readonly int index;
            readonly Transform[] body;
            readonly Transform clavL,clavR;
            readonly Quaternion[] bind;
            readonly CabinLimb left,right,bootL,bootR;
            readonly Vector3 forward,across;
            readonly Quaternion facing,shoulderL,shoulderR;
            readonly Vector3 atL,atR;
            readonly float phase;
            Vector2 neckTurn, neckVelocity, eyes, eyeVelocity;
            float attention, attentionSpeed, notice, brace, pressure;
            bool initialized;
            Vector3 goalL,goalR;
            bool tapL,tapR;

            public Operator(Transform parent,int index)
            {
                room=parent;
                this.index=index;
                post=CrewPost.Posts[index];
                actor=new CabinActor(parent,post.Id);
                phase=actor.Figure.Member.Motion.Phase;
                facing=post.Facing;
                forward=post.Forward;
                across=post.Across;
                var pelvis=actor.Bone("Pelvis");
                clavL=actor.Bone("L Clavicle");
                clavR=actor.Bone("R Clavicle");
                shoulderL=clavL.localRotation;
                shoulderR=clavR.localRotation;
                atL=clavL.localPosition;
                atR=clavR.localPosition;
                actor.Root.localPosition=post.Hip-facing*pelvis.localPosition;
                left=new CabinLimb(actor,true,true);
                right=new CabinLimb(actor,false,true);
                bootL=new CabinLimb(actor,true,false);
                bootR=new CabinLimb(actor,false,false);
                body=new[]{actor.Bone("Spine"),actor.Bone("Spine1"),actor.Bone("Spine2"),actor.Bone("Neck"),actor.Bone("Head")};
                bind=new Quaternion[body.Length];
                for (int i=0;i<body.Length;i++) bind[i]=body[i].rotation;
                actor.Root.localRotation=facing;
                if (!post.Standing) panel=new CrewDisplay(parent,post);
            }

            void Plant(CabinLimb boot,int side)
            {
                float s=post.Scale;
                float stance=post.Standing ? .166f : .139f*s;
                float depth=post.Standing ? .016f-side*.067f : (.421f+side*.021f)*s;
                var sole=post.Hip+Vector3.up*(post.Step-post.Hip.y)+forward*depth+across*(side*stance);
                Vector3 toe=(forward+across*(side*.118f)).normalized;
                boot.Place(room.TransformPoint(sole),boot.Upper.position+toe+Vector3.up*.2f,toe,Vector3.down,0);
            }

            public void Prepare()
            {
                Show(true,Vector3.zero,1f/60,0,0,0,1,false);
                // First entry can come much later, at any point in the work
                // cycle. Start gaze tracking from the actual entry pose.
                initialized=false;
                neckTurn=neckVelocity=eyes=eyeVelocity=Vector2.zero;
                attention=attentionSpeed=notice=0;
            }

            public bool Show(bool visible,Vector3 eye,float dt,float clock,float remaining,float hit,float health,bool reduced)
            {
                if (actor.Root.gameObject.activeSelf!=visible) actor.Root.gameObject.SetActive(visible);
                if (!visible) return false;
                float time=clock;
                float intensity=reduced ? .36f : 1;
                float breathing=actor.Figure.Member.Motion.Breath(time);
                brace=Mathf.Lerp(brace,hit,1-Mathf.Exp(-dt*11));
                pressure=Mathf.MoveTowards(pressure,remaining>0 ? 1 : 0,dt*2.6f);
                float hold=CrewMotion.Ease(pressure);
                CrewStroke a=CrewMotion.Hand(post,true,time,hold), b=CrewMotion.Hand(post,false,time,hold);
                panel?.Tick(time,a,b,health);

                // The upper body follows a reach, while hands stay registered
                // on the physical controls and the legs remain seated.
                float lean=(post.Standing ? 12.8f : post.Pilot ? 5.5f : 7.1f) +
                    intensity*(-.66f*breathing+1.2f*Mathf.Sin(.73f*time+phase)+brace*3.2f)
                    + (a.Key.y+b.Key.y)*15 + (post.Standing ? hold*2 : 0);
                float twist=(a.Key.y-b.Key.y)*25 + 1.2f*Mathf.Sin(time*.78f+phase) + neckTurn.x*FamilyMotion.ShoulderFollow;
                float roll=(a.Lift-b.Lift)*13 + intensity*.72f*Mathf.Sin(time*.61f+phase);
                var posture=new Vector3(lean,twist,roll);
                for (int i=0;i<4;i++)
                    body[i].rotation=facing*Quaternion.Euler(posture*(Mathf.Min(i+1,3)/3f))*bind[i];
                clavL.SetLocalPositionAndRotation(atL,shoulderL);
                clavR.SetLocalPositionAndRotation(atR,shoulderR);
                var posL=clavL.position;
                var posR=clavR.position;

                // In Bip01 the legs inherit Spine, and the two clavicles
                // inherit Neck. Carry the shoulders with the ribcage only.
                var l=clavL.rotation;
                var r=clavR.rotation;
                Look(eye,time,dt,posture,hold,intensity);
                clavL.SetPositionAndRotation(posL,l);
                clavR.SetPositionAndRotation(posR,r);
                Plant(bootL,-1);
                Plant(bootR,1);
                goalL=Press(left,a,-1);
                goalR=Press(right,b,1);
                tapL=a.Lift<.0002f;
                tapR=b.Lift<.0002f;
                initialized=true;
                return true;
            }

            public void Cast(CabinHandShadow shadows)
            {
                shadows.Hand(index,true,left);
                shadows.Hand(index,false,right);
            }

            Vector3 Press(CabinLimb limb,CrewStroke stroke,int side)
            {
                var point=post.Touch(stroke.Key)+post.Normal*(stroke.Lift*post.Scale);
                Vector3 target=room.TransformPoint(point);
                // Palms are slightly pitched. Keep the wrists behind the
                // pressing index and the elbows outside the torso.
                float pitch=post.Standing ? .40f : -.17f;
                var pole=limb.Upper.position+(across*(side*.30f)-Vector3.up*.8f-forward*.34f)*post.Scale;
                Vector3 normal=(-Vector3.up-pitch*forward).normalized;
                Vector3 finger=forward+across*(side*(post.Standing ? .07f : -.1f));
                limb.Place(target,pole,finger,normal,.23f+.7f*stroke.Pressure);
                return target;
            }

            void Look(Vector3 eye,float time,float dt,Vector3 posture,float hold,float intensity)
            {
                var face=room.InverseTransformPoint(body[4].position);
                var local=Quaternion.Inverse(facing)*(eye-face);
                bool nearby=local.z>.22f && local.sqrMagnitude<3.8f && Mathf.Abs(local.x)<1.28f*local.z;
                // Brief acknowledgement, then back to the job. Glances to
                // the aisle are reserved for pauses in the work.
                if (nearby) notice+=dt;
                else notice=0;
                float hello=nearby && notice>.18f && notice<1.4f ? 1 : 0;
                attention=Mathf.SmoothDamp(attention,hello,ref attentionSpeed,.24f,4,dt);
                float follow=attention*intensity*(1-hold);
                int offset=(int)post.Console;
                float glance=Mathf.Repeat(time+offset*1.46f-(post.Standing ? .55f : 0),6.37f+.31f*offset);
                float read=CrewMotion.Ease((glance-3.38f)/.57f)*(1-CrewMotion.Ease((glance-5.32f)/.58f));
                bool toLeft=Mathf.Sin(.99f*time+phase)>0;
                // Acquire the next key before reaching it.
                var stroke=CrewMotion.Hand(post,toLeft,time+.21f,hold);
                float focus=Mathf.Lerp(-1,1,CrewMotion.Ease(.5f+Mathf.Sin(.99f*time+phase)));
                float yaw=-focus*(8+37*Mathf.Abs(stroke.Key.x));
                float down=post.Standing ? 29 : post.Pilot ? 23 : 26;
                yaw=Mathf.Lerp(yaw,post.Standing ? 0 : (offset%2==0 ? 24 : -24),read);
                // A side check along the hatch during a lull. Turning only
                // the head allows Maria to keep both hands at the relay.
                float overShoulder=post.Standing ? read*(1-hold)*intensity : 0;
                yaw+=overShoulder*77;
                down=Mathf.Lerp(down,post.Standing ? 1 : 4,read);
                yaw=Mathf.Lerp(yaw,Mathf.Atan2(local.x,Mathf.Max(.01f,local.z))*Mathf.Rad2Deg,follow);
                down=Mathf.Lerp(down,-Mathf.Atan2(local.y,Mathf.Max(.01f,local.z))*Mathf.Rad2Deg,follow);
                Vector2 wish=new Vector2(Mathf.Clamp(yaw*.79f,-39,post.Standing ? 61 : 39),Mathf.Clamp(down,-19,29));
                if (!initialized) neckTurn=wish;
                neckTurn=Vector2.SmoothDamp(neckTurn,wish,ref neckVelocity,FamilyMotion.HeadResponse,97,dt);
                var direction=new Vector3(neckTurn.y,neckTurn.x,Mathf.Sin(phase+time*1.52f)*1.05f*intensity);
                body[3].rotation=facing*Quaternion.Euler(Vector3.Lerp(posture,direction,FamilyMotion.NeckShare))*bind[3];
                body[4].rotation=facing*Quaternion.Euler(direction)*bind[4];

                // Small reading saccades lead the next head adjustment, then settle.
                float scan=CrewMotion.Ease(.5f+Mathf.Sin(4.12f*time+phase)*2)-.5f;
                var target=FamilyMotion.EyeTarget(yaw-neckTurn.x,neckTurn.y-down);
                float gazeX=Mathf.Clamp(target.x+scan*.29f*read*(1-follow),-.8f,.8f);
                float gazeY=Mathf.Clamp(target.y-.59f*(1-read)*(1-follow),-.82f,.75f);
                eyes=Vector2.SmoothDamp(eyes,new Vector2(gazeX,gazeY),ref eyeVelocity,FamilyMotion.EyeResponse,12,dt);
                float l=CrewMotion.Blink(time,post,0),r=CrewMotion.Blink(time,post,.009f);
                float open=FamilyMotion.Openness(l,r);
                actor.Shape("blinkL",l);
                actor.Shape("blinkR",r);
                actor.Gaze(eyes*open);
                float wide=.04f+.09f*follow+.045f*read;
                float smile=.16f+follow*.23f+.065f*Mathf.Sin(time*.85f+phase);
                actor.Shape("wide",open*wide);
                actor.Shape("smile",smile);
                actor.Shape("browSad",.15f+.052f*Mathf.Sin(phase+time*1.2f));
                actor.Shape("browUp",.16f*read+.37f*follow);
                actor.Shape("browDown",.24f*brace);
                actor.Shape("squint",FamilyMotion.Squint(open,wide,.17f*brace+.09f*follow,smile));
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            public Reading Read() => new Reading
            {
                id=post.Id,visible=actor.Root.gameObject.activeInHierarchy,
                head=room.InverseTransformPoint(body[4].position),
                left=room.InverseTransformPoint(left.Contact),right=room.InverseTransformPoint(right.Contact),
                look=body[4].rotation*Quaternion.Inverse(bind[4])*Vector3.forward,
                errL=Vector3.Distance(left.Contact,goalL),errR=Vector3.Distance(right.Contact,goalR),
                tapL=tapL,tapR=tapR
            };
#endif
            public void Dispose()
            {
                actor.Dispose();
                panel?.Dispose();
            }
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [System.Serializable] sealed class Reading
        {
            public string id;
            public bool visible,tapL,tapR;
            public Vector3 head,left,right,look;
            public float errL,errR;
        }
        [System.Serializable] sealed class Sample { public Reading[] people; }
        public string Diagnostics()
        {
            var result=new Sample { people=new Reading[people.Length] };
            for (int i=0;i<people.Length;i++) result.people[i]=people[i].Read();
            return JsonUtility.ToJson(result);
        }
#endif
    }
}
