using Overlap.Simulation;
using UnityEngine;

public sealed partial class ArcadeCanvas
{
    private int peak, milestone;
    private float reward=-10;

    // Each marker lights once per climb. Backtracking can't farm another burst.
    private void Climb(float right,float x,float y)
    {
        float rail=right+14;
        Box(rail-2,Y(peak),4,peak*pitch,Gold);
        for(int row=4;row<GridSimulation.GoalRow;row+=4)
        {
            Diamond(rail,Y(row),12,Ink);
            Diamond(rail,Y(row),9,row<=peak?Gold:Lilac);
            if(row>peak) Diamond(rail,Y(row),6,Ink);
        }
        float t=(Time.time-reward)/.94f;
        if(t>=1 || milestone==0) return;
        Color tint=milestone==4?Aqua:milestone==8?Gold:Pink;
        float offset=Mathf.Min(mid*.708f,595);
        bool beside=mid+offset-right>330;
        float cx=beside?right+108:mid+offset,cy=beside?Y(milestone):242;
        if(!reduced)
        {
            cy-=t*13;
            Burst(x,y,t,16,92,tint);
            Glow(rail,Y(milestone),54,92,Alpha(tint,1-t));
        }
        Box(cx-75,cy-21,142,46,Ink,10);
        Box(cx-74,cy-25,138,42,tint,10);
        Label(milestone==4?"4 UP!":milestone==8?"HALFWAY!":"12 UP!",cx,cy-5,25,Ink,true);
    }

    private void Burst(float x,float y,float t,int count,float reach,Color c)
    {
        if(reduced || t>=1) return;
        for(int i=0;i<count;i++)
        {
            float a=i*2.4f, r=reach*(.52f+.48f*Noise(i+52))*(1-(1-t)*(1-t));
            float u=x+r*Mathf.Cos(a),v=y+r*Mathf.Sin(a)+reach*(.53f*t*t-.31f*t);
            float s=(1-t)*Mathf.Min(15,reach*.09f);
            Color tint=i%3==0?White:i%3==1?Gold:c;
            if(i%5==0) Spark(u,v,s,tint);
            else Box(u-s*.5f,v-s*.5f,s,s,tint);
        }
    }

    private void ReturnToStart(GridSimulation g)
    {
        float t=board.TransitionProgress;
        bool lost=board.Transition==Change.Death,rescue=board.Transition==Change.Rescued;
        float ax=X(board.Departure.X),ay=Mathf.Min(837,Y(board.Departure.Y));
        float bx=X(g.Edge),by=Y(0);
        if(!reduced)
        {
            Burst(ax,ay,t*1.6f,28,125,Pink);
            float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.86f,t));
            float arc=Mathf.Sin(u*Mathf.PI);
            float x=Mathf.Lerp(ax,bx,u)-pitch*arc,y=Mathf.Lerp(ay,by,u)-Mathf.Min(185,ay*.65f)*arc;
            for(int i=0;i<9;i++)
            {
                float a=i*Mathf.PI*2/9+u*5;
                Diamond(x+Mathf.Cos(a)*arc*36,y+Mathf.Sin(a)*arc*36,6*arc, i%2==0?White:Aqua);
            }
            Token(x,y,pitch*Mathf.Lerp(1.05f,.24f,Mathf.Sin(Mathf.PI*Mathf.Sqrt(t))),false);
            if(t>.78f) Burst(bx,by,(t-.78f)/.22f,12,65,Aqua);
        }
        else Token(bx,by,pitch*1.05f,false);

        float labelY=ay<420?550:282;
        Box(mid-184,labelY-32,352,64,Ink,16);
        Label(lost?"INTO THE FIRE":rescue?"SECOND CHANCE":"BACK TO START",mid,labelY-2,38,lost?Pink:Gold,true);
        if(rescue) Label($"+{GridSimulation.RescuePenaltyMs/1000} SECONDS",mid,labelY+60,24,White,true);
    }

    private void Celebrate(GridSimulation g)
    {
        float t=board.TransitionProgress;
        bool swap=board.Transition==Change.LevelStart;
        bool practice=board.Transition==Change.TutorialComplete;
        bool clear=!swap || t<.35f;
        float phase=swap?Mathf.Clamp01(t/.35f):t;
        Box(0,-1000,width,2900,Alpha(Ink,.49f));
        if(clear)
        {
            float lift=reduced?0:Mathf.Pow(1-phase,3)*152;
            Glow(mid,350,400,320,Alpha(Aqua,.44f));
            for(int i=-1;i<=1;i++)
            {
                float x=mid+125*i,y=297+Mathf.Abs(i)*48+lift;
                float r=i==0?94:60;
                Diamond(x,y,r,Ink);
                Diamond(x,y,r*.89f,Gold);
                Diamond(x,y,r*.7f,Night);
                Spark(x,y,r*.56f,White);
                Burst(x,y,phase,32,260,i==0?Gold:Aqua);
            }
            string heading=practice?"PRACTICE CLEAR":$"STAGE {g.Streak:00} CLEAR!";
            Label(heading,mid,497,85,Ink,true);
            Label(heading,mid,492,85,White,true);
            Label(practice?"GET READY":swap?"SWITCHING ROLES":"TRIAL COMPLETE",mid,585,32,Gold,true);
        }
        else
        {
            // Fixed seats, moving roles. Keep the final assignments readable for a full second.
            float u=reduced?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.59f,t));
            float side=g.RolesSwapped?1:-1;
            float arc=Mathf.Sin(u*Mathf.PI);
            float dx=side*Mathf.Lerp(-212,212,u),dy=arc*69;
            Label("SWAP ROLES!",mid,155,81,White,true);
            for(int seat=-1;seat<=1;seat+=2)
            {
                float x=mid+seat*212;
                bool shooter=seat==side;
                Color tint=shooter?Gold:Aqua;
                Round(x-176,272,352,336,24,Ink);
                Label(seat<0?"01    WASD  /  PAD 1":"02    ARROWS  /  PAD 2",x,306,25,White,true);
                if(u>.84f)
                {
                    Box(x-129,510,246,57,tint,12);
                    Label(shooter?"SHOOTER":"RUNNER",x,536,35,Ink,true);
                }
            }
            Token(mid+dx,427-dy,104-24*arc,true);
            Token(mid-dx,427+dy,104-24*arc,false);
            Label($"STAGE {g.Streak+1:00}     /     {Names[Theme(g.Streak)]}",mid,686,36,White,true);
            Box(mid-212,748,424,6,Night);
            Box(mid-212,748,424*(t-.35f)/.65f,6,Aqua);
        }
        if(!practice) Label("TIME HELD     "+Clock(board.Run.Result.AdjustedMs),mid,815,23,Lilac,true);
    }
}
