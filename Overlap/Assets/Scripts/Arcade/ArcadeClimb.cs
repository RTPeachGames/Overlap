using Overlap.Simulation;
using UnityEngine;

public sealed partial class ArcadeCanvas
{
    private int peak, milestone;
    private float reward=-10;

    // Each marker lights once per climb. Backtracking can't farm another burst.
    private void Climb(float edge,int side,float x,float y)
    {
        float rail=edge+side*14;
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
        bool beside=offset-Mathf.Abs(edge-mid)>330;
        float cx=beside?edge+side*108:mid+side*offset,cy=beside?Y(milestone):242;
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
        float bx=X(g.Home.X),by=Y(0);
        if(!reduced)
        {
            Burst(ax,ay,t*1.6f,28,125,Pink);
            float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.86f,t));
            float arc=Mathf.Sin(u*Mathf.PI);
            float x=Mathf.Lerp(ax,bx,u)-g.HomeSide*pitch*arc,y=Mathf.Lerp(ay,by,u)-Mathf.Min(185,ay*.65f)*arc;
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
        bool fire=board.Departure.Y<=GridSimulation.DeathRow;
        string damage=fire?"FIRE    -1 HEART":"WALL    -1/2 HEART";
        string notice=g.UsesHearts?damage:lost?"INTO THE FIRE":rescue?"SECOND CHANCE":"BACK TO START";
        Label(notice,mid,labelY-2,33,lost?Pink:Gold,true);
        if(g.UsesHearts)
        {
            Round(mid-144,labelY+36,288,52,10,Ink);
            Hearts(mid,labelY+62,g.HeartSlots,g.HalfHearts);
        }
        if(rescue) Label($"+{GridSimulation.RescuePenaltyMs/1000} SECONDS",mid,labelY+60,24,White,true);
    }

    // Pixel steps echo the square tiles. Draw left and right separately for exact half hits.
    private void Heart(float x,float y,float size,int halves)
    {
        float p=size/12;
        for(int side=-1;side<=1;side+=2)
        {
            bool full=halves>=(side<0?1:2);
            for(int row=0;row<10;row++)
            {
                int start=row==0?2:row==1?1:0;
                int end=row==0?4:row==1?5:Mathf.Min(6,10-row);
                float left=side<0?x-end*p:x+start*p;
                float top=y+(row-5)*p;
                Color c=full?Color.Lerp(Hex(0xFF6983),Hex(0xEC144D),row*.11f):Hex(0x55516F);
                Box(left,top,(end-start)*p,p+.5f,c);
            }
            if(full && side<0) Box(x-4*p,y-3*p,2*p,2*p,White);
        }
    }

    private void Hearts(float x,float y,int slots,int halves)
    {
        if(slots>8)
        {
            Heart(x-45,y,38,2);
            Label("x "+(halves/2)+(halves%2==0?"":".5"),x+22,y,32,White,true);
            return;
        }
        float spacing=Mathf.Min(46,262f/slots);
        for(int i=0;i<slots;i++)
            Heart(x+(i-(slots-1)*.5f)*spacing,y,spacing*.86f,halves-i*2);
    }

    private void Lives(GridSimulation g,float x)
    {
        Round(x-146,15,292,118,17,Alpha(Ink,.89f));
        Label("TEAM LIVES",x,34,21,White,true);
        Hearts(x,73,g.HeartSlots,g.HalfHearts);
        int next=g.NextHeartStage;
        int award=GridSimulation.HeartAward(next);
        string hint=next==0?"STAGE REWARDS COMPLETE":$"CLEAR {next:00}    +{award} HEART"+(award>1?"S":"");
        Label(hint,x,110,19,Gold,true);
    }

    // The scene's original role-switch clip has 100 ms of lead-in and a 2.5 s sweep.
    private const float ScratchAt=.92f;
    private bool scratched;
    private static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

    private void Celebrate(GridSimulation g)
    {
        bool swap=board.Transition==Change.LevelStart;
        bool practice=board.Transition==Change.TutorialComplete;
        float seconds=board.TransitionProgress*TetrisRoot.HandoffSeconds;
        int award=g.UsesHearts?GridSimulation.HeartAward(g.Streak):0;
        float land=swap?Ease(2.49f,TetrisRoot.HandoffSeconds,seconds):0;
        if(!reduced && land>0)
        {
            // Pull back from the exchange to the actual new arena, including its new width.
            zoom=Mathf.Lerp(1.34f,1,land);
            opacity=Ease(.05f,.91f,land);
            Arena(g,true);
            zoom=opacity=1;
        }
        Box(0,-1000,width,2900,Alpha(Ink,.54f*(1-land)));
        if(!swap || seconds<ScratchAt)
        {
            float phase=swap?seconds/ScratchAt:board.TransitionProgress;
            opacity=swap && !reduced?1-Ease(.79f,1,phase):1;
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
            if(award>0)
            {
                Label($"+{award} TEAM HEART"+(award>1?"S":""),mid,589,38,Gold,true);
                Hearts(mid,662,g.HeartSlots,g.HalfHearts-(phase<.26f?award*2:0));
            }
            else Label(practice?"GET READY":swap?"SWITCHING ROLES":"TRIAL COMPLETE",mid,585,32,Gold,true);
            opacity=1;
        }
        else
        {
            if(!scratched)
            {
                scratched=true;
                sound.SwitchRoles();
            }
            Exchange(g,seconds,reduced?0:land,award);
        }
        if(!practice && land<.5f) Label("TIME HELD     "+Clock(board.Run.Result.AdjustedMs),mid,815,23,Lilac,true);
    }

    private void Exchange(GridSimulation g,float seconds,float land,int award)
    {
        float enter=reduced?1:Ease(ScratchAt,1.14f,seconds);
        float u=reduced?1:Ease(1.03f,1.78f,seconds);
        float side=g.RolesSwapped?1:-1;
        float arc=Mathf.Sin(u*Mathf.PI);
        float dx=side*Mathf.Lerp(-212,212,u),dy=arc*69;
        opacity=enter*(1-Ease(0,.52f,land));
        zoom=1+.1f*(1-enter)-.14f*land;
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
        Label($"STAGE {g.Streak+1:00}     /     {Names[Theme(g.Streak)]}",mid,686,36,White,true);
        if(award>0) Label($"+{award} TEAM HEART"+(award>1?"S":""),mid,748,26,Gold,true);
        zoom=1;
        opacity=enter;
        if(land==0)
        {
            Token(mid+dx,427-dy,104-24*arc,true);
            Token(mid-dx,427+dy,104-24*arc,false);
        }
        else
        {
            float bend=Mathf.Sin(land*Mathf.PI)*side*99;
            float muzzle=MuzzleX(g);
            Token(Mathf.Lerp(mid+dx,muzzle,land),Mathf.Lerp(427,Y(g.Shooter.Y),land)-bend,
                Mathf.Lerp(104,pitch*1.12f,land),true);
            Token(Mathf.Lerp(mid-dx,X(g.Runner.X),land),Mathf.Lerp(427,Y(g.Runner.Y),land)+bend,
                Mathf.Lerp(104,pitch*1.05f,land),false);
        }
        opacity=1;
    }
}
