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
            readonly Vector3 seat;
            Vector3 posture,postureRate,locks,lockRate;
            float weight,weightRate,checking,checkRate;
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
                actor.Root.localPosition=seat=post.Hip-facing*pelvis.localPosition;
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
                ResetPose();
            }

            void ResetPose()
            {
                // First entry can come much later, at any point in the work
                // cycle. Start gaze tracking from the actual entry pose.
                initialized=false;
                neckTurn=neckVelocity=eyes=eyeVelocity=Vector2.zero;
                attention=attentionSpeed=notice=weight=weightRate=checking=checkRate=0;
                postureRate=lockRate=Vector3.zero;
                brace=pressure=0;
            }

            public bool Show(bool visible,Vector3 eye,float dt,float clock,float remaining,float hit,float health,bool reduced)
            {
                if (actor.Root.gameObject.activeSelf!=visible) actor.Root.gameObject.SetActive(visible);
                if (!visible) { if (initialized) ResetPose(); return false; }
                if (initialized && dt<=0) return true;
                dt=Mathf.Max(.00001f,dt);
                float time=clock;
                float intensity=reduced ? .36f : 1;
                float breathing=actor.Figure.Member.Motion.Breath(time);
                brace=Mathf.Lerp(brace,hit,1-Mathf.Exp(-dt*11));
                float desiredPressure=remaining>0 ? 1 : 0;
                pressure=initialized ? Mathf.MoveTowards(pressure,desiredPressure,dt*2.6f) : desiredPressure;
                float hold=CrewMotion.Ease(pressure);
                CrewStroke a=CrewMotion.Hand(post,true,time,hold), b=CrewMotion.Hand(post,false,time,hold);
                panel?.Tick(time,a,b,health);

                // Initiate a reach at the shoulder, then take its weight through
                // the spine. Don't steer the entire torso from a tapping wrist.
                var futureL=CrewMotion.Hand(post,true,time+.105f,hold);
                var futureR=CrewMotion.Hand(post,false,time+.105f,hold);
                float reachL=futureL.Key.y+.42f*futureL.Lift;
                float reachR=futureR.Key.y+.42f*futureR.Lift;
                float shift=reachL-reachR;
                float side=post.Standing ? .021f : .005f;
                float load=Mathf.Clamp(8*shift-.018f*neckTurn.x,-1,1)*intensity;
                if (!initialized) weight=load;
                weight=Mathf.SmoothDamp(weight,load,ref weightRate,.29f,3,dt);
                actor.Root.localPosition=seat+across*(side*weight)
                    -Vector3.up*(Mathf.Abs(weight)*side*.18f);
                var wish=new Vector3(
                    (post.Standing ? 12.8f : post.Pilot ? 5.5f : 7.1f)
                        +intensity*(-.8f*breathing+brace*3.2f+24*(reachL+reachR)-1.3f*checking)
                        +(post.Standing ? hold*2 : 0),
                    intensity*(shift*38+1.3f*weight)+neckTurn.x*(post.Standing ? .20f : FamilyMotion.ShoulderFollow),
                    2.4f*weight+.36f*breathing*intensity);
                if (!initialized) posture=wish;
                posture=Vector3.SmoothDamp(posture,wish,ref postureRate,.17f,48,dt);
                for (int i=0;i<4;i++)
                    body[i].rotation=facing*Quaternion.Euler(posture*(Mathf.Min(i+1,3)/3f))*bind[i];
                clavL.SetLocalPositionAndRotation(atL,shoulderL);
                clavR.SetLocalPositionAndRotation(atR,shoulderR);
                // Small clavicle protraction rather than translating the arm bone.
                Reach(clavL,-1,reachL,futureL.Lift,intensity);
                Reach(clavR,1,reachR,futureR.Lift,intensity);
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
                goalL=Press(left,a,-1,time,intensity);
                goalR=Press(right,b,1,time,intensity);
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

            void Reach(Transform shoulder,int side,float depth,float lift,float intensity)
            {
                float protract=side*(depth*54+brace*2.2f);
                shoulder.rotation=facing*Quaternion.Euler(0,-protract*intensity,
                    side*(lift*54+.34f*weight)*intensity)*Quaternion.Inverse(facing)*shoulder.rotation;
            }

            Vector3 Press(CabinLimb limb,CrewStroke stroke,int side,float time,float intensity)
            {
                var point=post.Touch(stroke.Key)+post.Normal*(stroke.Lift*post.Scale);
                Vector3 target=room.TransformPoint(point);
                // Pivot around the planted index. Let a high reach open the
                // elbow and the wrist, then flex the wrist as pressure builds.
                float height=stroke.Lift*intensity;
                float pitch=(post.Standing ? .40f : -.17f)+.045f*(stroke.Pressure-.75f)-.94f*height;
                float width=.30f+.7f*(Mathf.Abs(stroke.Key.x)-.15f)+.72f*height;
                var pole=limb.Upper.position+(across*(side*width)-Vector3.up*.8f-forward*(.34f-.7f*stroke.Key.y))*post.Scale;
                Vector3 normal=(-Vector3.up-pitch*forward).normalized;
                float swivel=side*(post.Standing ? .07f : -.1f)+1.53f*(stroke.Key.x-side*(post.Standing ? .21f : .155f));
                Vector3 finger=forward+across*swivel;
                limb.Place(target,pole,finger,normal,.34f+.58f*stroke.Pressure,time,intensity);
                return target;
            }

            void Look(Vector3 eye,float time,float dt,Vector3 posture,float hold,float intensity)
            {
                var face=room.InverseTransformPoint(body[4].position);
                var local=Quaternion.Inverse(facing)*(eye-face);
                bool nearby=local.z>.22f && local.sqrMagnitude<3.8f && Mathf.Abs(local.x)<1.28f*local.z;
                notice=nearby ? notice+dt : 0;
                float hello=notice>.18f && notice<1.34f ? 1 : 0;
                attention=Mathf.SmoothDamp(attention,hello,ref attentionSpeed,.22f,5,dt);
                float follow=attention*intensity*(1-hold);

                // Eyes acquire the task first. While checking the display the
                // hands stay put. A larger turn also recruits the shoulders.
                var key=CrewMotion.Focus(post,time,out float read);
                read*=1-hold;
                if (!initialized) checking=read;
                checking=Mathf.SmoothDamp(checking,read,ref checkRate,.12f,8,dt);
                var target=Quaternion.Inverse(facing)*(post.Touch(key)-face);
                float yaw=Mathf.Atan2(target.x,target.z)*Mathf.Rad2Deg;
                float down=Mathf.Atan2(-target.y,new Vector2(target.x,target.z).magnitude)*Mathf.Rad2Deg;
                float consoleYaw=post.Standing ? (key.y>0 ? 53 : 14) : post.Pilot ? -5
                    : post.Console==CrewConsole.Propulsion ? -13 : 13;
                yaw=Mathf.Lerp(yaw,consoleYaw,read);
                down=Mathf.Lerp(Mathf.Min(43,down),post.Standing ? 2 : 5,read);
                yaw=Mathf.Lerp(yaw,Mathf.Atan2(local.x,Mathf.Max(.01f,local.z))*Mathf.Rad2Deg,follow);
                down=Mathf.Lerp(down,-Mathf.Atan2(local.y,Mathf.Max(.01f,local.z))*Mathf.Rad2Deg,follow);
                yaw*=1-hold;
                down=Mathf.Lerp(down,26,hold);
                float share=Mathf.Lerp(.34f,.73f,Mathf.Max(follow,read));
                var wish=new Vector2(Mathf.Clamp(yaw*share*intensity,-39,post.Standing ? 54 : 39),
                    Mathf.Lerp(19,Mathf.Clamp(down*.63f,-17,post.Standing ? 28 : post.Pilot ? 21 : 25),intensity));
                if (!initialized) neckTurn=wish;
                if (dt>0) neckTurn=Vector2.SmoothDamp(neckTurn,wish,ref neckVelocity,FamilyMotion.HeadResponse*1.24f,96,dt);
                float tilt=-.076f*neckTurn.x+.36f*posture.z-.58f*follow;
                var direction=new Vector3(neckTurn.y,neckTurn.x,tilt);
                body[3].rotation=facing*Quaternion.Euler(Vector3.Lerp(posture,direction,FamilyMotion.NeckShare))*bind[3];
                body[4].rotation=facing*Quaternion.Euler(direction)*bind[4];
                if (actor.HairTip)
                {
                    // Suspended from the skull. Only the ends lag the turn.
                    // Maria's longer locks settle against her back when bowed.
                    Vector3 rest=post.Standing
                        ? new Vector3(.18f*direction.x,.43f*direction.y,.35f*direction.z)
                        : direction;
                    if (!initialized) locks=rest;
                    locks=Vector3.SmoothDamp(locks,rest,ref lockRate,post.Standing ? .19f : .13f,140,dt);
                    var swing=Vector3.ClampMagnitude(locks-rest,post.Standing ? 9 : 13);
                    actor.HairTip.rotation=facing*Quaternion.Euler(rest+intensity*swing)*bind[4];
                }

                // The residual counter-rotation keeps the iris on target as
                // the slower head catches up. Eyelids follow downward gaze.
                var offset=FamilyMotion.EyeTarget(yaw-neckTurn.x,neckTurn.y-down);
                offset.x=Mathf.Clamp(offset.x,-.91f,.91f);
                offset.y=Mathf.Clamp(offset.y,-.77f,.76f);
                if (!initialized) eyes=offset;
                if (dt>0) eyes=Vector2.SmoothDamp(eyes,offset,ref eyeVelocity,FamilyMotion.EyeResponse,16,dt);
                float l=CrewMotion.Blink(time,post,0),r=CrewMotion.Blink(time,post,.009f);
                float open=FamilyMotion.Openness(l,r);
                float lower=Mathf.Max(0,-eyes.y)*.105f;
                actor.Shape("blinkL",l+(1-l)*lower);
                actor.Shape("blinkR",r+(1-r)*lower);
                actor.Gaze(eyes);
                float wide=.025f+.12f*follow+.09f*checking;
                float smile=.065f+follow*.29f+checking*.073f;
                actor.Shape("wide",open*wide);
                actor.Shape("smile",smile);
                actor.Shape("browSad",.06f+.045f*checking);
                actor.Shape("browUp",.19f*checking+.33f*follow);
                actor.Shape("browDown",.19f*brace+.075f*(1-checking)*(1-follow));
                actor.Shape("squint",FamilyMotion.Squint(open,wide,.17f*brace+.05f*follow,smile));
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            public Reading Read() => new Reading
            {
                id=post.Id,visible=actor.Root.gameObject.activeInHierarchy,
                head=room.InverseTransformPoint(body[4].position),
                left=room.InverseTransformPoint(left.Contact),right=room.InverseTransformPoint(right.Contact),
                wristL=room.InverseTransformPoint(left.End.position),wristR=room.InverseTransformPoint(right.End.position),
                gaze=body[4].rotation*Quaternion.Inverse(bind[4])*Quaternion.Euler(-eyes.y*12,eyes.x*17,0)*Vector3.forward,
                look=body[4].rotation*Quaternion.Inverse(bind[4])*Vector3.forward,
                hair=actor.HairTip ? actor.HairTip.rotation*Quaternion.Inverse(bind[4])*Vector3.forward : Vector3.zero,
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
            public Vector3 head,left,right,look,wristL,wristR,gaze,hair;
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
