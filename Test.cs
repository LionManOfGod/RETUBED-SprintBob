using System;
class Test
{
    static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
    static void Main()
    {
        foreach(int fps in new[]{72,90,120})
        foreach(float neutral in new[]{0f,1.7f})
        {
            float dt=1f/fps;
            var b=new Bob();
            float Feed(float amplitude,float hz,float seconds,float radius=1,float offset=0)
            {
                float peak=0;
                for(int i=0;i<(int)Math.Round(fps*seconds);i++)
                {
                    float x=radius,y=0;
                    b.Direction(ref x,ref y);
                    b.SetMovement(x!=0,2.5f,4.5f);
                    b.Sample(neutral+offset+amplitude*(float)Math.Sin(i*dt*2*hz*Math.PI),dt);
                    peak=Math.Max(peak,b.Boost);
                }
                return peak;
            }
            float Run(float amp,float hz,float duration=5,float radius=1,float height=1.613f)
            {
                b.Calibrate(height,neutral);
                Feed(amp,hz,duration,radius);
                return b.Target(2.5f,4.5f);
            }
            // As players have it.
            Feed(0,0,1);
            float smallQuick=Run(.03f,4), middle=Run(.08f,2.5f), hop22=Run(.11f,2f), full=Run(.15f,1.6f);
            Console.WriteLine($"As shipped: quick 6cm {smallQuick:F2}, 16cm {middle:F2}, 22cm {hop22:F2}, 30cm {full:F2}");
            Check(smallQuick>3 && smallQuick<middle && middle<hop22 && Math.Abs(full-6.75f)<.001f,"shipped values");
            b=new Bob { sensitivity=100 };
            Feed(0,0,1);
            Check(b.Ready && b.Boost==0,"auto calibration");
            foreach(float radius in new[]{0f,.05f,.10f,.11f,.25f,.5f,1f})
            {
                float x=radius,y=0;
                b.Direction(ref x,ref y);
                Check(x==(radius>.10f?1:0) && y==0,"deadzone");
                if(radius<=.10f) continue;
                x=-.6f*radius; y=.8f*radius;
                b.Direction(ref x,ref y);
                Check(Math.Abs(x+.6f)<.00001f && Math.Abs(y-.8f)<.00001f,"direction");
            }
            float slow=Run(.02f,1.5f), run=Run(.04f,2), sprint=Run(.06f,2.25f), max=Run(.07f,2.5f);
            Console.WriteLine($"{fps} Hz at {neutral}m: targets {slow:F2} / {run:F2} / {sprint:F2} / {max:F2} m/s");
            Check(slow>2.7f && slow<3.6f && run>4 && run<5 && sprint>4.5f && sprint<5.5f && max>sprint && max<6f,"progression");
            Check(Math.Abs(run-Run(.04f,2,5,.11f))<.001f,"stick");
            Check(Math.Abs(Run(.03f,2,5,1,1.2f)-Run(.045f,2,5,1,1.8f))<.001f,"height scaling");
            foreach (float sign in new[]{-1f,1f})
            {
                b.Calibrate(1.665389f,neutral);
                int beats=b.Beats;
                for(int attempt=0;attempt<2;attempt++)
                {
                    if(attempt>0) Feed(0,0,1);
                    Check(b.Boost==0,"idle");
                    for(int j=1;j<=7;j++)
                    {
                        b.SetMovement(true,2.5f,4.5f);
                        b.Sample(neutral+sign*j*.003f,dt);
                        if(j<7) Check(b.Boost==0,"minimum travel");
                    }
                    Check(b.Boost>.5f && b.Boost<=1.5f && b.Beats==beats,"first movement before reversal");
                }
            }
            // Top speed belongs to big, quick jumps. Amplitude is half the travel.
            float pogo=Run(.03f,4), bob16=Run(.08f,2.5f), hop=Run(.11f,2f), jump=Run(.15f,1.6f), higher=Run(.22f,1.6f), lazy=Run(.15f,.9f);
            Console.WriteLine($"Quick {pogo:F2}, 16cm {bob16:F2}, hop {hop:F2}, jump {jump:F2}, higher {higher:F2}, slow big {lazy:F2}");
            Check(pogo>4.4f && pogo<5.3f,"quick small bobs are decent, not fastest");
            Check(bob16<6.5f && hop>bob16 && jump>=hop && Math.Abs(jump-6.75f)<.001f,"height earns top speed");
            Check(higher>=jump-.01f && higher<=6.751f,"no height limit");
            Check(lazy<pogo,"slow big bobs are not fast");
            // The shape of the boost, without the 6.75 m/s limit.
            b.topSpeed=99;
            b.sensitivity=50; b.maximum=1.79f;
            float userQuick=Run(.08f,2.5f), userJump=Run(.15f,1.6f);
            Console.WriteLine($"At 50% / 179%: 16cm {userQuick:F2}, jump {userJump:F2}");
            Check(userJump>7.85f && userJump<=8.056f && userQuick>5 && userQuick<6.5f,"low sensitivity still reaches top speed");
            // Each slider changes only its own part.
            b.maximum=3;
            b.rhythmBoost=120; b.heightBoost=60;
            float fastQuick=Run(.04f,2.5f), fastJump=Run(.15f,1.6f);
            b.rhythmBoost=60;
            float baseQuick=Run(.04f,2.5f), baseJump=Run(.15f,1.6f);
            b.heightBoost=120;
            float tallQuick=Run(.04f,2.5f), tallJump=Run(.15f,1.6f);
            Check(Math.Abs((fastQuick-2.5f)-2*(baseQuick-2.5f))<.02f && Math.Abs(tallQuick-baseQuick)<.01f,"small bobs follow only the speed slider");
            Check(Math.Abs(tallJump-baseJump-2.7f)<.02f && Math.Abs(fastJump-baseJump-2.7f)<.02f,"jumps follow both sliders");
            b.rhythmBoost=0;
            Check(Run(.04f,2.5f)==2.5f && Run(.15f,1.6f)>7.8f,"height only");
            b.rhythmBoost=60; b.heightBoost=0;
            Check(Math.Abs(Run(.15f,1.6f)-5.2f)<.02f,"rhythm only");
            b.heightBoost=60;
            b.sensitivity=100; b.maximum=2; b.topSpeed=6.75f;
            // Uneven jumping: a dip, launch and ballistic flight above standing.
            b.Calibrate(1.625f,neutral);
            for(int i=0;i<fps*4;i++){
                b.SetMovement(true,2.5f,4.5f);
                float cycleTime=(i*dt)%.62f, flight=.38f;
                float up=cycleTime<flight ? 4.9f*cycleTime*(flight-cycleTime) : -.12f*(float)Math.Sin((cycleTime-flight)/(.62f-flight)*Math.PI);
                b.Sample(neutral+up,dt);
            }
            Console.WriteLine($"Ballistic jump {b.Target(2.5f,4.5f):F2}, stroke {b.LastStroke*1000:F0} mm");
            Check(b.Target(2.5f,4.5f)>6.74f && b.Target(2.5f,4.5f)<=6.751f,"real jump arc");
            // One disturbance in the middle of steady jumping must not drop the pace.
            float Dip(string kind)
            {
                b.Calibrate(1.625f,neutral);
                float steady=0, low=99, phase=0, small=1;
                for(int i=0;i<fps*5;i++)
                {
                    float t=i*dt;
                    bool slow=kind=="late" && phase>=8 && phase<8.5f;
                    phase+=dt*2.3f*(slow?.68f:1);
                    float y=.12f*(float)Math.Cos(phase*2*Math.PI);
                    float w=(phase-7.5f)/2.3f/.075f+.5f; // Landing shake at the lowest point.
                    if(kind=="shake" && w>0 && w<1) y+=.04f*(float)Math.Pow(Math.Sin(w*Math.PI),2);
                    bool ground=!(kind=="step" && t>3.2f && t<3.38f);
                    b.SetMovement(true,2.5f,4.5f,ground);
                    b.Sample(neutral+y,dt);
                    if(t>2.8f && t<3) steady=b.Boost;
                    if(t>3 && t<4.5f) { low=Math.Min(low,b.Boost); small=Math.Min(small,b.LastStroke); }
                }
                Console.WriteLine($"{kind}: {steady:F2} falls to {low:F2}, smallest stroke {small*1000:F0} mm");
                return low/steady;
            }
            float shaken=Dip("shake"), delayed=Dip("late"), stepped=Dip("step");
            Check(shaken>.75f && delayed>.65f && stepped>.65f,"one disturbance keeps the pace");
            Check(Run(.06f,2,.4f)>2.5f,"single stroke");
            Check(Run(.06f,2,1)>4.9f,"direct response");
            Check(Feed(.06f,2,3,0)==0 && Feed(0,0,1)==0,"stationary");
            Check(Feed(.005f,3,3)==0 && Feed(.015f,8,2)==0,"vibration");
            b.Calibrate(1.613f,neutral);
            for(int i=0;i<fps*2;i++)
            {
                b.SetMovement(true,2.5f,4.5f);
                b.Sample(neutral-.2f*(1-(float)Math.Cos(i*dt*Math.PI)),dt);
                Check(b.Boost<=1.5f,"crouch cannot sprint");
            }
            // A typical jog can run mostly below the standing calibration.
            b.Calibrate(1.664f,neutral);
            Feed(.05f,2,4,1,-.055f);
            float lowered=b.Target(2.5f,4.5f);
            float deep=Run(.095f,2);
            b.Calibrate(1.664f,neutral);
            for(int i=0;i<fps*4;i++){
                b.SetMovement(true,2.5f,4.5f);
                double phase=(i*2.0/fps)%1;
                double half=phase<.28 ? phase/.28 : 1+(phase-.28)/.72;
                b.Sample(neutral+.04f*(float)Math.Cos(half*Math.PI),dt);
            }
            float uneven=b.Target(2.5f,4.5f);
            Console.WriteLine($"Lowered {lowered:F2}, deep {deep:F2}, uneven {uneven:F2}");
            Check(lowered>4.5f && deep>5 && uneven>4,"natural rhythm");
            // Irregular frame samples, slight height drift, and intermittent ground loss.
            b.Calibrate(1.664f,neutral);
            var rng=new Random(101);
            float time=0;
            for(int i=0;i<fps*4;i++){
                float step=dt*(.8f+.4f*(float)rng.NextDouble());
                time+=step;
                b.SetMovement(true,2.5f,4.5f,i%19!=0);
                float noise=.004f*((float)rng.NextDouble()-.5f);
                b.Sample(neutral-.06f+.045f*(float)Math.Sin(time*4*Math.PI)+noise,step);
            }
            Check(b.Boost>1.4f,"drift and brief ground loss");
            for(int i=0;i<fps;i++){
                b.SetMovement(true,2.5f,4.5f,false);
                b.Sample(neutral,dt);
            }
            Check(b.Boost==0,"sustained air");
            Check(Feed(.04f,2,2,0)==0,"stationary after drop");
            b.minimumMm=50;
            Check(Run(.02f,2)==2.5f,"distance gate");
            b.minimumMm=20;
            b.sensitivity=50;
            Check(Math.Abs(Run(.04f,2)-2.5f-(run-2.5f)*.5f)<.01f,"sensitivity");
            b.sensitivity=100;
            // Same trajectory, two independent response settings.
            float direct=Run(.06f,2,.75f);
            b.riseMs=500;
            Check(Run(.06f,2,.75f)<direct-.25f*(direct-2.5f) && direct>4.9f,"rise time");
            b.riseMs=0;
            Run(.06f,2);
            float initial=b.Boost;
            Feed(0,0,.15f);
            float early=b.Boost;
            Feed(0,0,.25f);
            float late=b.Boost;
            Console.WriteLine($"Stop boost: {initial:F2} -> {early:F2} at 150ms -> {late:F2} at 400ms");
            Check(early>initial*.4f && early<initial && late<initial*.075f,"quick slowdown");
            Feed(0,0,.4f);
            Check(b.Boost==0,"return to walk");
            b.slowdownMs=600;
            Run(.06f,2);
            Feed(0,0,.4f);
            Check(b.Boost>late*2,"slower option");
            b.slowdownMs=300;
            Run(.06f,2);
            Feed(.025f,2,.5f);
            Check(b.Boost>1.25f && b.Boost<initial,"ease to a lower pace");
            Feed(.025f,2,1);
            Check(b.Boost>1.15f && b.Boost<1.5f,"maintain lower pace");
            Feed(.06f,2,.75f);
            Check(b.Boost>2.5f,"resume high pace");
            b.SetMovement(false,2.5f,4.5f);
            Check(b.Boost==0,"release cancels boost");
            b.maximum=1.25f;
            Check(Math.Abs(Run(.14f,1.6f)-5.625f)<.01f && b.Target(4.5f,4.5f)<=5.625f,"cap");
            b.Sample(float.NaN,dt);
            Check(!b.Ready && b.Boost==0,"tracking loss");
            b.Sample(neutral,dt);
            Check(b.Ready && b.Height==1.613f,"resume");
            b.Sample(neutral+.5f,dt);
            Check(!b.Ready,"tracking jump");
            b.Calibrate(1.4f,float.NaN);
            b.Sample(neutral,dt);
            Check(b.Ready && b.Height==1.4f,"deferred calibration");
            b.maximum=1;
            Check(Run(.07f,2.5f)==2.5f,"disabled");
            Console.WriteLine("PASS");
        }
    }
}
