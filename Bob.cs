using System;

internal sealed class Bob
{
    internal float deadzone=.10f, halfRange=.08f;
    internal float sensitivity=50, maximum=2, riseMs=0, slowdownMs=300, minimumMm=20, fullMm=280;
    // Metres per second. Nothing goes faster, whatever the bobbing.
    internal float topSpeed=6.75f;
    internal float Top(float sprint) => Math.Min(sprint*maximum, Math.Max(sprint,topSpeed));
    // The most that rhythm and height can each add, as a percentage of sprint speed.
    internal float rhythmBoost=60, heightBoost=60;
    internal float Height { get; private set; }
    internal bool Ready { get; private set; }
    internal float Boost { get; private set; }
    float anchor, elapsed, calibratedHeight, calibratedY, previous;
    float capacity, sprintSpeed, clock, extreme, extremeTime, lastTurn, lastTime, lastDuration, lastDistance;
    float effort, fadeAfter, lastMotion, motionY;
    bool moving, tracking, hasTurn, grounded;
    float unsupported, startY, startTime;
    bool starting;
    internal int Beats { get; private set; }
    internal float LastStroke { get; private set; }
    internal float LastPeriod { get; private set; }
    int direction;
    // Why the rhythm last ended, for the log.
    internal string Ended { get; private set; } = "none";

    internal void Direction(ref float x, ref float y)
    {
        float length = (float)Math.Sqrt(x*x+y*y);
        if (!Numbers.Finite(length) || length <= deadzone) { x=y=0; return; }
        x/=length;
        y/=length;
    }

    internal void SetMovement(bool active, float walk, float sprint, bool onGround=true)
    {
        grounded = onGround;
        capacity = Math.Max(0, Top(sprint)-walk);
        sprintSpeed = sprint;
        moving = active && maximum>1 && walk>0 && sprint>0;
        if (!moving) Stop();
        else Boost = Math.Min(capacity, Boost);
    }

    internal float Target(float baseline, float sprint) =>
        !moving || baseline<=0 ? baseline : Math.Min(baseline+Boost, Math.Max(baseline,Top(sprint)));

    void ForgetRhythm()
    {
        tracking=hasTurn=starting=false;
        direction=0;
        clock=lastDuration=effort=lastMotion=fadeAfter=0;
    }

    internal void Stop()
    {
        moving=false;
        unsupported=0;
        Boost=0;
        ForgetRhythm();
    }

    internal void Calibrate(float height, float y)
    {
        ClearCalibration();
        if (!Numbers.Finite(height) || height<.4f || height>2.5f) return;
        calibratedHeight=height;
        calibratedY=Numbers.Finite(y) ? y : float.NaN;
        if (Numbers.Finite(calibratedY)) Resume(y);
    }

    internal void ClearCalibration()
    {
        calibratedHeight=0;
        Reset();
    }

    void Reset()
    {
        Ready=false;
        elapsed=0;
        Stop();
    }

    void Resume(float y)
    {
        if (!Numbers.Finite(calibratedY)) calibratedY=y;
        anchor=calibratedY;
        Height=calibratedHeight;
        previous=y;
        Ready=true;
    }

    internal void Sample(float y, float dt)
    {
        if (!Numbers.Finite(y) || !Numbers.Finite(dt) || dt<=0 || dt>.12f)
        {
            Reset();
            return;
        }
        if (!Ready)
        {
            if (calibratedHeight>0) { Resume(y); return; }
            if (elapsed==0 || Math.Abs(y-anchor)>.015f) { elapsed=0; anchor=y; }
            elapsed+=dt;
            if (elapsed<.45f) return;
            Height=anchor>=1 && anchor<=2.3f ? anchor : 1.665389f;
            previous=y;
            Ready=true;
            return;
        }
        float prior=previous;
        float delta=Math.Abs(y-prior);
        previous=y;
        if (delta>.3f*Height || delta>7*dt) { Reset(); return; }
        if (!moving) return;
        // Preserve rhythm across a missed ground ray, but never build speed in air.
        if (!grounded)
        {
            unsupported+=dt;
            // Steps and ledges lose the ground briefly. Only a real fall ends it.
            if (unsupported>.30f) { Ended="off the ground"; Stop(); }
            return;
        }
        unsupported=0;

        float scale=Height/1.665389f;
        float position=(y-anchor)/scale;
        // Only the low side is limited. A real jump may go as high as it likes.
        if (position<-.35f)
        {
            // A crouch or large change of stance cannot seed the next stroke.
            Ended="head too low";
            ForgetRhythm();
            Follow(0,dt);
            return;
        }
        // A new step can begin while the stick is already held. Use the
        // preceding sample, so the first frame of motion counts too.
        if (tracking && clock-lastMotion>.20f) ForgetRhythm();
        if (!tracking)
        {
            startY=(prior-anchor)/scale;
            startTime=clock;
            starting=startY>=-.35f;
            TrackTurn(startY);
            motionY=startY;
            lastMotion=clock;
        }
        clock+=dt;
        // A normal reversal pauses briefly. A longer pause should start the
        // slowdown even when the previous stroke was unusually slow.
        if (Math.Abs(position-motionY)>=.003f)
        {
            motionY=position;
            lastMotion=clock;
        }
        if (starting && direction==0 && Math.Abs(position-startY)<.002f) startTime=clock;
        TrackTurn(position);
        if (starting)
        {
            // Before the first turn, estimate effort from travel speed. Bound
            // this provisional boost because a crouch starts the same way.
            float travel=Math.Abs(position-startY);
            float elapsedStroke=clock-startTime;
            if (travel>=minimumMm*.001f && travel<=.16f && elapsedStroke<=.45f)
            {
                float speed=travel/Math.Max(.05f,elapsedStroke);
                effort=Opening(speed);
                fadeAfter=clock+.22f;
            }
        }
        if (effort>0 && (clock>fadeAfter || clock-lastMotion>.10f))
        {
            Ended=clock>fadeAfter ? "no new bob in time" : "head stopped";
            effort=0;
        }
        Follow(Math.Min(capacity,effort),dt);
    }

    void Follow(float target, float dt)
    {
        // Independent response times. Zero rise follows the measured pace
        // immediately. The falling curve sheds 95% of the difference in slowdownMs.
        float ms=target>Boost ? riseMs : slowdownMs;
        if (ms<=0 || Math.Abs(target-Boost)<.02f) Boost=target;
        else Boost=target+(Boost-target)*(float)Math.Exp(-3000f*dt/ms);
    }

    // Before a full cycle is measured, only rhythm can add speed.
    float Opening(float speed) => Math.Min(1.5f, speed*3f*sensitivity/100f)*rhythmBoost/60f;

    static float Smooth(float from, float to, float value)
    {
        float t=Math.Max(0,Math.Min(1,(value-from)/(to-from)));
        return t*t*(3-2*t);
    }

    void TrackTurn(float y)
    {
        // Ignore reversals smaller than a few millimetres. Time the actual
        // extremum, not the later frame that confirms the direction change.
        float threshold=Math.Min(.012f, minimumMm*.0005f);
        // In a steady rhythm, a wobble much smaller than the bobs is headset
        // shake from landing, not a turn. Once the rhythm fades, small bobs count.
        if (lastDuration>0 && clock<=fadeAfter)
            threshold=Math.Max(threshold,Math.Min(.045f,lastDistance*.2f));
        if (!tracking) { tracking=true; extreme=y; extremeTime=clock; return; }
        float diff=y-extreme;
        if (direction==0)
        {
            if (Math.Abs(diff)<threshold) return;
            direction=Math.Sign(diff);
        }
        else if (diff*direction<=-threshold)
        {
            starting=false;
            if (hasTurn) Stroke(Math.Abs(extreme-lastTurn),extremeTime-lastTime);
            lastTurn=extreme;
            lastTime=extremeTime;
            hasTurn=true;
            direction=-direction;
        }
        else if (diff*direction<=0) return;
        extreme=y;
        extremeTime=clock;
    }

    void Stroke(float distance, float seconds)
    {
        // Score the whole cycle. A quick rise and slower descent still count.
        LastStroke=distance;
        if (seconds<.075f || seconds>.85f || distance<minimumMm*.001f)
        {
            // Restart the measurement, but keep the pace until it would fade anyway.
            lastDuration=0;
            return;
        }
        if (lastDuration==0)
        {
            // First complete peak-to-trough measurement, even if the opening
            // partial movement was smaller than the distance setting.
            float opening=Opening(distance/seconds);
            effort=clock<=fadeAfter ? Math.Max(effort,opening) : opening;
            fadeAfter=clock+Math.Min(.45f,seconds+.10f);
        }
        float cycle=lastDuration+seconds;
        if (lastDuration>0 && cycle>=.18f && cycle<=1.4f)
        {
            float height=(lastDistance+distance)*.5f;
            float period=cycle*.5f;
            float cadence=Math.Min(1f,.27f/period);
            float quick=Math.Min(1,Math.Min(2*halfRange,height)/period * cadence * 2.4f * sensitivity/100f);
            // The rest needs height and pace together. A big jump needs longer
            // than a small bob, so full pace is a 0.64 s cycle, fading by 1.1 s.
            float jump=Smooth(.10f,Math.Max(.11f,fullMm*.001f),height);
            float pace=1-Smooth(.32f,.55f,period);
            float big=jump*pace;
            // A full jump is also full rhythm, whatever the sensitivity.
            effort=sprintSpeed*(Math.Max(quick,big)*rhythmBoost + big*heightBoost)/100f;
            fadeAfter=clock+period+Math.Min(.12f,period*.4f);
            LastPeriod=cycle;
            Beats++;
        }
        lastDuration=seconds;
        lastDistance=distance;
    }
}
