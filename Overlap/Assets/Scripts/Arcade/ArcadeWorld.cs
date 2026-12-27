using UnityEngine;

public sealed partial class ArcadeCanvas
{
    private static readonly string[] Names = { "SUNSET RELAY", "ICE FALLS", "ORBITAL", "EMBER SEA" };
    private static readonly Color[] Sky = { Hex(0x371477), Hex(0x0B4465), Hex(0x351A67), Hex(0x621932) };
    private static readonly Color[] Haze = { Hex(0xFB4C86), Hex(0x77FFE7), Hex(0xA994FF), Hex(0xFF763C) };
    private static float Noise(int index)
    {
        uint n = unchecked((uint)index * 2654435761u);
        n = unchecked((n ^ (n >> 15)) * 2246822519u);
        return (n >> 16) / 65536f;
    }

    private const int StagesPerTheme=3;
    private static int Theme(int stage) => stage/StagesPerTheme%Names.Length;

    private void World(int stage,bool title)
    {
        int id=Theme(stage);
        float depth=(stage%StagesPerTheme)*.5f;
        Color dusk=Color.Lerp(Sky[id],Ink,.4f*depth);
        Color light=Color.Lerp(Haze[id],Haze[(id+1)%Names.Length],.32f*depth);
        Fill(-1,-1000,width+2,1000,Ink,Ink);
        Fill(-1,0,width+2,350,Ink,dusk);
        Fill(-1,350,width+2,250,dusk,light);
        float sun = title ? mid : mid+Mathf.Min(358,mid*.48f);
        Glow(sun,420,590,440,Alpha(light,.65f));
        for (int i=1;i<=112;i++)
        {
            float x=Noise(i)*width,y=Noise(i+190)*460;
            float v=.56f+.38f*Mathf.Sin(time*1.6f+i);
            if (i%13==0) Spark(x,y,3+2*v,Alpha(White,v));
            else Box(x,y,2,2,Alpha(White,v));
        }
        if (id==0 || id==3)
        {
            float r=title ? 248 : 150;
            float y=title?370:id==3?264-depth*28:410-depth*105;
            Glow(sun,y,r*1.48f,r*1.48f,Alpha(Gold,.44f));
            for(int i=-100;i<100;i++)
            {
                float a=i*.01f, b=(i+1)*.01f;
                float x1=r*Mathf.Sqrt(1-a*a), x2=r*Mathf.Sqrt(1-b*b);
                Color c=Color.Lerp(Hex(0xFFF692),Pink,(a+1)*.52f);
                Quad(new Vector2(sun-x1,y+r*a),new Vector2(sun+x1,y+r*a),
                    new Vector2(sun+x2,y+r*b+.5f),new Vector2(sun-x2,y+r*b+.5f),c,c);
            }
        }
        if(id==3)
        {
            // The final sky becomes an eclipse with an incandescent rim.
            Glow(sun,264-depth*28,245,245,Alpha(Gold,.53f));
            Dot(sun+6,262-depth*28,137,Ink);
            Disc(sun+6,262-depth*28,134,134,Ink,Hex(0x59203E),80);
        }
        if (id==1)
        {
            // A diffuse aurora. No scrolling strips or gaps between samples.
            Glow(mid*.63f,280,mid*.93f,240,Alpha(Aqua,.44f));
            Glow(mid*1.6f,353,mid*.86f,260,Alpha(Aqua,.47f));
            Dot(sun,334,76+18*depth,Hex(0xB9FCFF));
            Dot(sun-25,311,70+18*depth,dusk);
        }
        if (id==2)
        {
            Disc(sun,300,163,163,Lilac,Hex(0x815CF1),96);
            Dot(sun+45,277,146,dusk);
            for(int moon=0;moon<3;moon++)
            {
                float x=mid-Mathf.Min(336,mid*.53f)-moon*106;
                float y=274+moon*38+depth*42;
                float r=69-moon*26;
                Disc(x,y,r,r,White,Lilac,48);
                Dot(x-9,y+8,r*.92f,dusk);
            }
            for (int i=0;i<5;i++)
            for (int j=0;j<90;j++)
            {
                Vector2 Ring(float a)
                {
                    float t=a*Mathf.PI/45;
                    return new Vector2(sun+(295+i*6)*Mathf.Cos(t),300-82*Mathf.Cos(t)+(31+i*3)*Mathf.Sin(t));
                }
                var a=Ring(j);var b=Ring(j+1);
                if (j>45 && Mathf.Abs(a.x-sun)<150) continue;
                Line(a.x,a.y,b.x,b.y,i==0?6:2,i==0?Gold:Lilac);
            }
        }
        if(id==3) Volcano(mid-Mathf.Min(mid*.81f,570),depth);
        for(int layer=0;layer<3;layer++)
        {
            Color shade=Color.Lerp(dusk,Ink,.15f+layer*.35f);
            for(int i=0;i<48;i++)
            {
                float x=width*i/46, w=width/46+1;
                float h=35+(160+60*Mathf.Sin(i*.5f))*Noise(1+i+100*layer)-layer*24;
                if(id==0)
                {
                    float y=600-h;
                    Fill(x,y,w,h,shade,Color.Lerp(shade,Ink,.45f));
                    Box(x+w*.16f,y-9,w*.5f,10,shade);
                    if (i%3==0)
                    {
                        Box(x+w*.4f,y-40,2,38,shade);
                        Dot(x+w*.4f,y-40,2,Pink);
                    }
                    if(layer!=0)
                    for(int k=0;k<8;k++)
                    {
                        if (Noise(i+k*35+1)<.45f || k*13+18>h) continue;
                        Box(x+5,y+7+13*k,w*.23f,4,Alpha(i%2==0?Aqua:Pink,.55f));
                        Box(x+w*.55f,y+7+13*k,w*.28f,4,Alpha(Gold,.42f));
                    }
                }
                else
                {
                    float peak=x+(id==3 ? w*2.7f : w*.6f);
                    float slope=id==3 ? w : w*4;
                    float top=595-h*1.4f;
                    Vector2 p=new Vector2(peak,top), foot=new Vector2(x,601);
                    Quad(p,p,foot,new Vector2(x-slope,601),Color.Lerp(shade,light,.53f),shade);
                    Quad(p,p,new Vector2(x+slope,601),foot,shade,Ink);
                    if(id==1 && h>94)
                    {
                        Vector2 a=Vector2.Lerp(p,new Vector2(x-slope,601),.24f);
                        Vector2 b=Vector2.Lerp(p,new Vector2(x+slope,601),.17f);
                        Quad(p,p,b,a,White,Alpha(Aqua,.2f));
                    }
                }
            }
        }

        Fill(-1,598,width+2,302,Color.Lerp(dusk,Ink,.35f),Ink);
        Box(-1,900,width+2,1000,Ink);
        Glow(sun,603,420,150,Alpha(light,.2f));
        // A still, layered silhouette keeps movement concentrated on the board.
        for(int i=0;i<28;i++)
        {
            float x=i*width/28f;
            float y=592-Noise(i+315)*63;
            if(id==0)
            {
                Fill(x,y,width/28f+1,726-y,Hex(0x12102C),Alpha(Ink,0));
                Box(x+8,y+7,10,3,Alpha(light,.5f));
            }
            else
            {
                var a=new Vector2(x,y);
                Quad(a,a,new Vector2(x+120,712),new Vector2(x-120,712),Ink,Alpha(Ink,0));
            }
        }
        if(!title)
        {
            if(id==1 || id==3)
            {
                bool snow=id==1;
                for(int i=1;i<=60+depth*45;i++)
                {
                    float t=Mathf.Repeat(Noise(i+70)+time*(snow?.032f:.11f)*(.7f+Noise(i+23)),1);
                    float x=Noise(i+74)*width+Mathf.Sin(time+i)*8;
                    float y=snow?150+t*630:835-t*515;
                    Diamond(x,y,1.3f+Noise(i+47)*2.8f,Alpha(snow?White:Gold,Mathf.Sin(t*Mathf.PI)*.78f));
                }
            }
            Fill(0,0,width,324,Alpha(Ink,.89f),Alpha(Ink,0));
            Fill(0,548,width,295,Alpha(Ink,0),Alpha(Ink,.52f));
        }
    }

    private float heat;
    private void Volcano(float x,float depth)
    {
        float y=356-34*depth;
        Color hot=Hex(0xFF512C);
        Glow(x,y,358,274,Alpha(hot,.82f));
        Quad(new Vector2(x-43,y),new Vector2(x+43,y),new Vector2(x+335,600),new Vector2(x-333,600),Hex(0x862246),Ink);
        for(int i=-2;i<=2;i++)
        {
            float u=x+i*19,v=y;
            for(int j=1;j<=7;j++)
            {
                float a=x+i*(19+13*j)+16*(Noise(i+j*8)-.5f),b=y+j*32;
                Line(u,v,a,b,11-j,Color.Lerp(Gold,hot,j/5f));
                u=a;v=b;
            }
        }
        Disc(x,y,46,9,White,Gold);
        for(int i=0;i<42;i++)
        {
            float t=Mathf.Repeat(Noise(i)+time*.35f,1);
            float dx=(Noise(i+51)-.5f)*250;
            Diamond(x+dx*t,y-t*(1-t)*(175+Noise(i+37)*395),5*(1-t),Gold);
        }
    }

    private void Furnace(float left,float right,float floor,Overlap.Simulation.GridSimulation game)
    {
        float risk=game.SupportId!=0 ? Mathf.InverseLerp(4,-3,game.Runner.Y) : 0;
        heat=reduced ? risk : Mathf.MoveTowards(heat,risk,Time.deltaTime*2.7f);
        float span=right-left;
        Color red=Hex(0xF32E22),orange=Hex(0xFF791C),core=Hex(0xFFF099);
        float depth=85+heat*95;
        Glow(mid,floor,span*.95f,depth*1.55f,Alpha(red,.47f+heat*.45f));
        Fill(left,floor-depth,span,depth,Alpha(red,0),Alpha(red,.8f));
        for(int layer=0;layer<3;layer++)
        {
            float size=layer==0?1:layer==1?.68f:.33f;
            Color c=layer==0?red:layer==1?orange:core;
            int samples=(int)(span/3);
            float Height(int i)
            {
                float x=(float)i/samples*span;
                float phase=x*.048f+layer;
                float wave=Mathf.Sin(phase+time*3.4f)+.6f*Mathf.Sin(phase*2.3f-time*4.6f)
                    +.32f*Mathf.Sin(phase*3.7f+time*6.4f);
                return (9+(22+heat*29)*Mathf.Pow(.5f+.25f*wave,2)*2.1f)*size;
            }
            float prev=Height(0);
            for(int i=1;i<=samples;i++)
            {
                float h=Height(i);
                float x=left+(i-1)*span/samples, u=left+i*span/samples;
                Quad(new Vector2(x,floor-prev),new Vector2(u,floor-h),new Vector2(u,floor+6),
                    new Vector2(x,floor+6),c,Color.Lerp(c,core,.7f));
                prev=h;
            }
        }
        for(int i=0;i<32;i++)
        {
            float a=Mathf.Repeat(Noise(i+9)+time*(.34f+Noise(i)*.36f),1);
            float x=left+10+Noise(i+39)*(span-20)+Mathf.Sin(time*4+i)*7;
            float y=floor-a*depth;
            Diamond(x,y,3.8f*(1-a),Color.Lerp(core,red,a));
        }
        // Cast-iron grate at the actual death boundary. Never mask a legal tile.
        Box(left-15,floor+5,span+30,17,Ink);
        for(float x=left-11;x<right+5;x+=18)
            Box(x,floor+9,10,8,Color.Lerp(red,Gold,heat),4);
        for(int side=-1;side<=1;side+=2)
        {
            float x=mid+side*(span*.5f+16);
            Fill(x-6,floor-80,12,84,Alpha(Ink,0),Ink);
            for(int i=0;i<4;i++)
                Box(x-5,floor-16-i*17,10,11,Color.Lerp(orange,Ink,Mathf.Clamp01(i*.27f-heat*.6f)));
        }
    }

    // Keep the jam silhouettes. Color supplements shape and never replaces it.
    private void Token(float x,float y,float s,bool shooter)
    {
        Color accent=shooter?Gold:Aqua;
        float pulse=1+.09f*Mathf.Sin(time*4);
        Glow(x,y,s*1.35f*pulse,s*1.35f*pulse,Alpha(accent,.48f));
        if (shooter)
        {
            Dot(x,y,s*.53f,Ink);
            Dot(x,y,s*.46f,Gold);
            Dot(x,y,s*.34f,Ink);
            Dot(x,y,s*.26f,White);
        }
        else
        {
            Diamond(x,y,s*.64f,Ink);
            Diamond(x,y,s*.55f,Aqua);
            Diamond(x,y,s*.395f,Ink);
            Diamond(x,y,s*.28f,White);
        }
    }

    private void Diamond(float x,float y,float r,Color color) =>
        Quad(new Vector2(x,y-r),new Vector2(x+r,y),new Vector2(x,y+r),new Vector2(x-r,y),color,color);
}
