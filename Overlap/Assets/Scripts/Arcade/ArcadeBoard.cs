using Overlap.Simulation;
using UnityEngine;

public sealed partial class ArcadeCanvas
{
    private float blocked=-10,launch=-10,bonus=-10,step=-10;
    private Cell miss,from,previous;
    private bool heartBonus;
    private float pitch,baseline;

    private void React(GridEvent change)
    {
        sound.Play(change,board.Departure.Y<=GridSimulation.DeathRow);
        switch (change.Kind)
        {
            case Change.Blocked: blocked=Time.time; miss=change.Position; break;
            case Change.Spawn:
                if (change.Position.Y<GridSimulation.SpawnRow) launch=Time.time;
                break;
            case Change.Step: case Change.Carry:
                from=previous; previous=change.Position; step=Time.time;
                if(!board.Game.Tutorial && change.Position.Y>peak)
                {
                    peak=change.Position.Y;
                    if(peak%4==0) { milestone=peak; reward=Time.time; }
                }
                break;
            case Change.KnotCollected: case Change.HeartCollected:
                heartBonus=change.Kind==Change.HeartCollected;
                bonus=Time.time;
                break;
            case Change.LevelStart:
                scratched=false;
                peak=milestone=0; previous=change.Position;
                reward=blocked=bonus=launch=step=-10;
                break;
            case Change.Reset: case Change.Rescued:
                previous=change.Position; break;
        }
    }

    private static Color PieceColor(Shape shape)
    {
        switch (shape)
        {
            case Shape.Square: return Gold;
            case Shape.Row: return Hex(0x56E7FF);
            case Shape.Plus: return Hex(0xC68BFF);
            case Shape.ZigZag: return Hex(0xFF688F);
            default: return Hex(0x55F9B8);
        }
    }

    private void Cluster(Shape shape,float x,float y,float s,bool preview=false,Pickup pickup=Pickup.None)
    {
        Vector2 center=Vector2.zero;
        for(int i=0;i<4;i++)
        {
            Cell c=Piece.Offset(shape,i);
            center+=new Vector2(c.X,c.Y)*.25f;
        }
        for(int i=0;i<4;i++)
        {
            Cell c=Piece.Offset(shape,i);
            Tile(x+(c.X-center.x)*s,y-(c.Y-center.y)*s,s,PieceColor(shape),preview?0:3);
        }
        PickupIcon(pickup,x-center.x*s,y+center.y*s,s*.57f);
    }

    private void PickupIcon(Pickup pickup,float x,float y,float radius)
    {
        if(pickup==Pickup.Clock) ClockIcon(x,y,radius);
        if(pickup!=Pickup.Heart) return;
        Glow(x,y,radius*2,radius*2,Alpha(Pink,.84f));
        Dot(x,y,radius*1.1f,White);
        Dot(x,y,radius,Ink);
        Heart(x,y+1,radius*1.56f,2);
        Spark(x+.78f*radius,y-.7f*radius,.27f*radius,White);
    }

    private void Tile(float x,float y,float s,Color c,int direction)
    {
        // Equal pitch on both axes keeps each four-cell silhouette legible.
        float h=s*.5f,l=x-h,t=y-h,d=Mathf.Max(3,s*.12f);
        Color top=Color.Lerp(c,White,.55f),rim=Color.Lerp(c,Ink,.49f);
        Box(l,t,s,s,Ink);
        Box(l+1,t+1,s-2,s-2,rim);
        Box(l+1,t+1,s-2,s-d-1,c);
        Box(l+1,t+1,s-2,d,top);
        Box(l+1,t+d,d*.64f,s-2*d,Color.Lerp(c,White,.2f));
        Box(l+s-d,t+d,d-1,s-2*d,Color.Lerp(c,Ink,.25f));
        Color face=direction==0?Color.Lerp(c,Ink,.28f):c;
        Fill(l+d,t+d,s-2*d,s-2*d,face,Color.Lerp(face,Ink,.21f));
        if (direction==3) return;
        if (direction==0)
            Box(x-s*.14f,y-s*.05f,s*.28f,s*.1f,Alpha(Ink,.55f));
        else
        {
            float dx=direction==2?0:s*.09f*direction,dy=direction==2?s*.09f:0;
            Line(x-dx+2*dy,y-dy-2*dx,x+dx,y+dy,s*.08f,Ink);
            Line(x-dx-2*dy,y-dy+2*dx,x+dx,y+dy,s*.08f,Ink);
        }
    }

    private void ClockIcon(float x,float y,float r)
    {
        Glow(x,y,r*2,r*2,Alpha(Pink,.84f));
        Dot(x,y,r*1.14f,Ink);
        Dot(x,y,r,Pink);
        Dot(x,y,r*.79f,White);
        Dot(x,y,r*.63f,Ink);
        Line(x,y,x,y-r*.46f,r*.16f,White);
        Line(x,y,x+r*.35f,y+r*.18f,r*.16f,White);
        Dot(x,y,r*.1f,White);
        Box(x-r*.21f,y-r*1.24f,r*.42f,r*.25f,Pink);
        Spark(x+r*.86f,y-r*.61f,r*.24f,White);
    }

    private float X(int col) => mid+col*pitch;
    private float Y(int row) => baseline-row*pitch;

    private float MuzzleX(GridSimulation g) => X(g.Shooter.X)-g.HomeSide*.46f*pitch;

    private void Arena(GridSimulation g,bool landing=false)
    {
        bool lesson=g.Tutorial;
        pitch=lesson?82:40;
        baseline=lesson?672:727;
        int first=1-g.Edge, last=g.Edge-1, low=lesson?0:-3, top=g.FinishRow;
        float half=(last+.5f)*pitch;
        float left=mid-half,right=mid+half;
        float y0=Y(top)-pitch/2, bottom=Y(low)+pitch/2;
        float height=bottom-y0;
        var accent=Haze[Theme(g.Streak)];
        Glow(mid,450,half+245,570,Alpha(accent,.65f));
        Round(left-21,y0-16,half*2+42,height+32,18,Ink);
        Round(left-15,y0-10,half*2+30,height+20,12,Hex(0x383164));
        Box(left-10,y0-7,half*2+20,height+14,Ink);
        Fill(left,y0,half*2,height,Hex(0x201943),Hex(0x0F142D));
        if (!lesson) Fill(left,Y(0),half*2,bottom-Y(0),Alpha(Pink,0),Alpha(Pink,.47f));
        for(int i=first;i<=last;i++)
        {
            Box(X(i)-pitch/2,y0,1,height,Alpha(Lilac,.11f));
            for (int j=low;j<=top;j++)
            {
                if (i==first) Box(left,Y(j)-pitch/2,half*2,1,Alpha(Lilac,.11f));
                if (g.FixedBlock(new Cell(i,j)) is Shape locked)
                    Tile(X(i),Y(j),pitch,PieceColor(locked),0);
            }
        }
        float goal=Y(top);
        Fill(left,y0,half*2,pitch,Aqua,Alpha(Aqua,.13f));
        for(int i=first;i<=last;i++)
        {
            float y=goal+3+Mathf.Sin(time*5)*3;
            Line(X(i)-9,y,X(i),y-7,4,White);
            Line(X(i)+9,y,X(i),y-7,4,White);
        }
        Box(left-9,y0,4,height,g.HomeSide>0?Aqua:Pink);
        Box(right+5,y0,4,height,g.HomeSide>0?Pink:Aqua);
        Label(lesson?"REACH THE GATE":"G A T E",mid,y0-39,22,White,true);
        if (!lesson) Furnace(left,right,bottom,g);
        float aim=Y(g.Shooter.Y);
        for(float x=left;x<right-5;x+=14) Box(x,aim-1,7,3,Gold);
        foreach (var piece in g.Pieces)
        for (int i=0;i<4;i++)
        {
            Cell c=piece.Unit(i);
            if (Mathf.Abs(c.X)>=g.Edge || c.Y<low || c.Y>top) continue;
            Tile(X(c.X),Y(c.Y),pitch,PieceColor(piece.Shape),piece.Falling?2:piece.Velocity.X);
        }
        bool entryBonus=false;
        foreach(var piece in g.Pieces)
        {
            if (!(piece.BonusCell is Cell c) || Mathf.Abs(c.X)>=g.Edge || c.Y<low || c.Y>top) continue;
            if(c.Y==0 && c.X==g.HomeSide*last) entryBonus=true;
            PickupIcon(piece.Bonus,X(c.X),Y(c.Y),pitch*.49f);
        }

        float shot=reduced?0:Mathf.Clamp01(1-(Time.time-launch)*5);
        int side=g.HomeSide;
        float gx=MuzzleX(g);
        if(!landing) Token(gx-side*shot*8,aim,pitch*1.12f,true);
        Line(gx+side*pitch*.62f,aim-6,gx+side*pitch*.75f,aim,3,Gold);
        Line(gx+side*pitch*.62f,aim+6,gx+side*pitch*.75f,aim,3,Gold);
        if(shot>0) Spark(side>0?left:right,aim,shot*23,Gold);
        Box(gx-24,aim+pitch*.72f,48,6,Ink);
        Box(gx-24,aim+pitch*.72f,48*(1-g.CooldownRemaining/(float)GridSimulation.CooldownTicks),5,Gold);

        float home=X(g.Home.X),pad=pitch*.55f;
        Round(home-pad-2,Y(0)-pad-2,pad*2+4,pad*2+4,9,Aqua);
        Round(home-pad,Y(0)-pad,pad*2,pad*2,7,Ink);
        if(g.SupportId!=0)
        {
            Diamond(home,Y(0),pad*.52f,Aqua);
            Diamond(home,Y(0),pad*.32f,Ink);
        }
        if(!lesson)
        {
            Round(home-32,Y(0)+pad+5,64,26,6,Ink);
            Label("HOME",home,Y(0)+pad+17,17,Aqua,true);
        }
        float rx=X(g.Runner.X),ry=Y(g.Runner.Y);
        float moving=reduced?0:Mathf.Clamp01(1-(Time.time-step)/.072f);
        if(Mathf.Abs(from.X-g.Runner.X)+Mathf.Abs(from.Y-g.Runner.Y)==1)
        {
            rx=Mathf.Lerp(rx,X(from.X),moving*moving);
            ry=Mathf.Lerp(ry,Y(from.Y),moving*moving)-Mathf.Sin(moving*Mathf.PI)*6;
        }
        previous=g.Runner;
        if(Time.time-blocked<.24f)
        {
            float x=X(miss.X),y=Y(miss.Y);
            if (miss.Y>=low && miss.Y<=top && Mathf.Abs(miss.X)<=g.Edge+1)
            {
                Line(x-7,y-7,x+7,y+7,4,Pink);
                Line(x-7,y+7,x+7,y-7,4,Pink);
            }
            if (!reduced) rx+=Mathf.Sin((Time.time-blocked)*65)*3;
        }
        float trail=(Time.time-step)/.24f;
        if(!reduced && trail<1 && Mathf.Abs(from.X-g.Runner.X)+Mathf.Abs(from.Y-g.Runner.Y)==1)
        {
            for(int i=0;i<5;i++)
            {
                float phase=i*Mathf.PI*.4f;
                Diamond(X(from.X)+Mathf.Cos(phase)*trail*24,Y(from.Y)+Mathf.Sin(phase)*trail*24,
                    5*(1-trail),Aqua);
            }
        }
        if (!landing && board.Transition.HasValue)
        {
            if(!lesson && !g.Finished) Hud(g,left,shot);
            ReturnToStart(g);
            return;
        }
        if(!lesson) Climb(side>0?right:left,side,rx,ry);
        if(!landing) Token(rx,ry,pitch*1.05f,false);
        if(g.Runner.X==g.Home.X && !entryBonus)
        {
            float x=X(side*last)+Mathf.Sin(time*6)*4;
            Line(x+side*6,ry-8,x-side*3,ry,4,White);
            Line(x+side*6,ry+8,x-side*3,ry,4,White);
        }
        if(Time.time-bonus<1.1f)
        {
            float y=ry+(ry<150?1:-1)*(49+(Time.time-bonus)*(reduced?0:28));
            Box(rx-58,y-18,110,37,Pink,6);
            Label(heartBonus?"+1 HEART":"-2 SEC",rx,y,21,White,true);
        }
        if(landing)
        {
            // Keep the side panels inside the viewport while the playfield pulls back.
            zoom=1;
            opacity=Ease(.46f,1,opacity);
        }
        if (lesson) Lesson(g);
        else Hud(g,left,shot);
    }

    private void Lesson(GridSimulation g)
    {
        float offset=Mathf.Min(mid*.69f,546),l=mid-offset,r=mid+offset;
        bool entered=g.Runner.X<g.Edge;
        bool bridge=g.SupportAt(new Cell(1,3))!=0;
        int stage=!entered?0:g.Runner.Y<2?1:g.Runner.Y==2&&!bridge?2:3;
        Label("PRACTICE    /    "+(stage+1)+" OF 4",mid,70,30,Gold,true);
        for(int i=0;i<4;i++) Box(mid-110+56*i,109,48,5,i<=stage?Gold:Night,2);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side<0?l:r;
            bool shooter=side<0,active=shooter==(stage==2);
            var tint=shooter?Gold:Aqua;
            Round(x-159,285,318,304,23,active?tint:Hex(0x524582));
            Round(x-156,288,312,298,21,Ink);
            Label(shooter?"01    SHOOTER":"02    RUNNER",x,332,30,tint,true);
            Box(x-112,378,214,65,active?tint:Night,10);
            Label(shooter?(g.Shooter.Y==3?"A":g.Shooter.Y<3?"W":"S"):stage==0?"LEFT ARROW":"UP ARROW",x,406,30,active?Ink:Lilac,true);
        }
        Label(g.Shooter.Y==3?"Shoot left":"Aim at the gap",l,489,24,White);
        Label(g.Shooter.Y==3?"to fill the gap.":g.Shooter.Y<3?"Move up with W.":"Move down with S.",l,523,24,White);
        Label(stage==0?"Step onto purple.":stage==1?"Climb two tiles.":stage==2?"Wait for a bridge.":"Hold UP to finish!",r,490,24,White);
        Label("You need a tile to move.",r,529,21,Lilac);
        if (Button("SPACE    /    SKIP",mid,828,248,White)) GameManager.Instance.EndTutorial();
        Label("ESC    PAUSE",width-116,120,20,White);
        if (click && mouse.x>width-205 && Mathf.Abs(mouse.y-120)<30) GameManager.Instance.TogglePause();
    }

    private void NextPiece(GridSimulation g,float x,float shot)
    {
        // Keep the silhouette stationary as the shooter aims. Only firing lights the rim.
        if(shot>0) Glow(x,438,145,148,Alpha(Gold,.65f*shot));
        Round(x-90,349,180,178,16,Ink);
        Round(x-86,353,172,170,13,Color.Lerp(Gold,White,shot));
        Round(x-83,356,166,164,10,Night);
        Box(x-56,340,104,40,Gold,8);
        Label("NEXT",x,358,27,Ink,true);
        var pickup=g.PreviewBonus;
        // Fit three-row pieces between the header and the reward strip.
        bool tall=g.Preview==Shape.Hook || g.Preview==Shape.ZigZag;
        float size=tall && pickup!=Pickup.None?29:36;
        float center=pickup==Pickup.None?450:430;
        if(g.Preview==Shape.Hook) center+=size*.25f;
        Cluster(g.Preview,x,center,size,true,pickup);
        if(pickup!=Pickup.None)
        {
            bool life=pickup==Pickup.Heart;
            Box(x-72,481,138,33,life?Pink:Aqua,6);
            Label(life?"+1 HEART":"-2 SEC",x,496,22,Ink,true);
        }
    }

    private void Hud(GridSimulation g,float left,float shot)
    {
        float offset=Mathf.Min(mid*.708f,595);
        float l=mid-offset,r=mid+offset;
        var score=board.Run.Result;
        if(g.UsesHearts) Lives(g,l);
        else Label("OVERLAP",l,83,50,White,true);
        Label($"STAGE     {g.Streak+1:00}",l,153,23,Aqua);
        Label(Names[Theme(g.Streak)],l,198,41,White,true);
        Label("RUN TIME",r,82,21,White);
        Label(Clock(score.AdjustedMs),r,141,63,White,true);
        if (score.BonusMs>0 || score.PenaltyMs>0)
            Label($"BONUS   -{score.BonusMs/1000f:0.#}s      PENALTY   +{score.PenaltyMs/1000f:0.#}s",r,198,18,White);

        bool swapped=g.RolesSwapped;
        float preview=mid-g.HomeSide*(mid-left+168);
        NextPiece(g,preview,shot);
        // Stack the controls below the preview on smaller screens and wider boards.
        float beside=left-168-90-148-14;
        float shift=beside<158?274:0;
        float shooter=Mathf.Min(l,shift>0?left-230:beside);
        float runner=r;
        if(g.HomeSide<0)
        {
            shooter=width-shooter;
            runner=l;
        }
        Panel(shooter,Gold,swapped?"02    SHOOTER":"01    SHOOTER",shift);
        Panel(runner,Aqua,swapped?"01    RUNNER":"02    RUNNER");
        Label(swapped?"ARROWS   /   PAD 2":"WASD   /   PAD 1",shooter,368+shift,21,White);
        Label(swapped?"WASD   /   PAD 1":"ARROWS   /   PAD 2",runner,368,21,White);
        Label(swapped?"Up / Down    Aim":"W / S    Aim",shooter,418+shift,23,Lilac);
        Label(swapped?"Left / Right    Fire":"A / D    Fire",shooter,454+shift,23,Lilac);
        if(g.UsesHearts)
        {
            Label("WALL    -1/2 HEART",runner,418,22,Lilac,true);
            Label("FIRE    -1 HEART",runner,454,22,Lilac,true);
        }
        else
        {
            Label("Step on blocks.",runner,418,23,Lilac);
            Label("Ride them to the gate.",runner,454,23,Lilac);
        }
        PickupIcon(Pickup.Clock,runner-109,541,18);
        Label("-2 SEC",runner-51,541,20,White,true);
        PickupIcon(Pickup.Heart,runner+29,541,18);
        Label("+1 HEART",runner+92,541,19,White,true);
        Box(runner-123,644,246,2,Aqua);
        var f=g.Focus;
        string status=f.ActiveTicks>0?$"{f.Settings.SpeedPercent}%   /   {f.ActiveTicks*g.StepSeconds:0.0}s":
            f.Charges>0?$"{f.Charges} / {f.Settings.Capacity}":$"{f.UntilCharge*g.StepSeconds:0.0}s";
        Label("FOCUS    "+status,runner,677,27,Aqua,true);
        Label("Q  /  R SHIFT     Slow time",runner,719,21,White);
        if(g.HasSecondChance) Label("SECOND CHANCE",runner,784,20,Gold);
        Label("ESC    /    PAUSE",runner,835,22,White,true);
        if(!board.Transition.HasValue && click && Mathf.Abs(mouse.x-runner)<120 && Mathf.Abs(mouse.y-835)<30) GameManager.Instance.TogglePause();

        if(board.Transition.HasValue) return;
        float hintY=shift>0?810:690;
        float hintX=g.HomeSide>0?l:r;
        if (g.Runner.Y<0)
        {
            Label("CLIMB!",hintX,hintY,44,Gold,true);
        }
        else if (g.SupportId==0 || (g.Streak==0 && g.Runner.Y<=6) || Time.time-blocked<1.3f)
        {
            Label(Hint(g),hintX,hintY,23,White);
        }
    }

    private string Hint(GridSimulation g)
    {
        if(g.Runner.X==g.Home.X) return g.RolesSwapped?"Runner    Press D":"Runner    Press LEFT";
        if(g.Runner.Y<=0 && g.Runner.X*g.HomeSide>1) return g.HomeSide>0?"Keep moving left.":"Keep moving right.";
        if(g.SupportAt(g.Runner+new Cell(0,1))!=0) return g.RolesSwapped?"Runner    Press W":"Runner    Press UP";
        if(g.Streak==0 && g.Runner.Y==5 && g.Runner.X==1)
            return "Runner    Move left";
        int row=g.Runner.Y+1;
        if(g.Shooter.Y!=row) return "Aim "+(g.Shooter.Y<row?"higher":"lower")+" with "+(g.RolesSwapped?"arrows":"W / S");
        return g.RolesSwapped?"Shooter    Fire with RIGHT":"Shooter    Fire with A";
    }

    private void Panel(float x,Color c,string heading,float shift=0)
    {
        bool shooter=c==Gold;
        float half=shooter?148:158;
        Round(x-half,277+shift,half*2,shooter?213:327,19,Alpha(Ink,.94f));
        Box(x-143,273+shift,274,58,c,12);
        Label(heading,x+18,299+shift,30,Ink,true);
        if(shooter) Dot(x-106,301+shift,12,Ink);
        else
        {
            Diamond(x-106,301+shift,14,Ink);
            Box(x-122,486+shift,244,2,Night);
        }
    }
}
