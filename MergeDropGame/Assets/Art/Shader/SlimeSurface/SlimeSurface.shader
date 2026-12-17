Shader "SlimeDrop/Surface"
{
 Properties
 {
    [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    _Elements ("Elements", 2D) = "white" {}
    _Tier ("Tier", Float) = 0
    _KnockedOut ("Knocked Out", Float) = 0
    [HideInInspector] _FaceUVScale ("Face UV Scale", Vector) = (1,1,0,0)
    _Gaze ("Gaze", Vector) = (0,0,0,0)
 }
 SubShader
 {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
    Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    Pass
    {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        Data vert(appdata_base v)
        {
            Data o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=v.texcoord.xy;
            return o;
        }
        sampler2D _Elements;
        float _Tier, _KnockedOut;
        float4 _Gaze;
        float4 _FaceUVScale;
        float3 pigment(int k)
        {
            if(k==0) return float3(231,0,18)/255;
            if(k==1) return float3(245,151,1)/255;
            if(k==2) return float3(246,239,15)/255;
            if(k==3) return float3(158,217,155)/255;
            if(k==4) return float3(35,172,56)/255;
            if(k==5) return float3(14,111,183)/255;
            if(k==6) return float3(98,27,133)/255;
            if(k==7) return 1;
            return .065;
        }
        float mask(float d,float aa) { return 1-smoothstep(-aa,aa,d); }
        float3 mirror(float2 p,float t)
        {
            float z=sqrt(max(.001,1-dot(p,p)));
            float2 grid=float2(atan2(p.x,z),asin(clamp(p.y,-1,1)))*6;
            float2 tile=floor(grid);
            float2 edge=abs(frac(grid)-.5);
            float seam=smoothstep(.41,.49,max(edge.x,edge.y));
            float band=sin(tile.x*.68+tile.y*.28-t*.85);
            float silver=.61+.19*band+.15*sin(dot(tile,float2(13.1,7.4)));
            float3 c=silver*float3(.89,.96,1.04);
            if(band>.84) c=float3(.99,.99,1);
            else if(band<-.82) c=float3(.29,.32,.42);
            return lerp(c,float3(.17,.19,.24),seam);
        }
        float3 elementPattern(float2 p,int k,float t)
        {
            float r=length(p);
            float2 u=p;
            if(k==12) u+=.038*sin(p.yx*8+float2(-2,1)*t);
            if(k==14) u*=1+.075*sin(9*p.x+3*t)*cos(7*p.y-2*t);
            if(k==15)
            {
                float a=t*.51+.35*sin(10*r+2*t);
                u=float2(p.x*cos(a)-p.y*sin(a),p.x*sin(a)+p.y*cos(a));
                u*=1+.06*sin(15*r+3*t);
            }
            float2 center=float2((k==13||k==15)?.75:.25,k<14?.75:.25);
            float3 c=tex2D(_Elements,center+clamp(u,-.975,.975)*.25).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            c=LinearToGammaSpace(c);
            #endif
            if(k==12) c.g*=.8+.2*sin(t*3+p.y*8);
            if(k==13) c=lerp(c*float3(.46,.74,.92),c,smoothstep(-.2,.2,sin(t*1.3)-p.y+.09*sin(12*p.x)));
            if(k==15) c*=smoothstep(.21,.31,r);
            return c;
        }
        float3 pattern(float2 p,int k,float t)
        {
            float3 color = pigment(k);
            if(k==9) color = pigment(clamp((int)((.9-p.y+.16*p.x)*3.9),0,6));
            else if(k==10) color = mirror(p,t);
            else if(k==11)
            {
                float2 q=float2(abs(p.x),p.y);
                float spot=min(length(q-float2(.43,.72))-.18,length(q-float2(.78,.28))-.15);
                spot=min(spot,length(p-float2(0,.89))-.22);
                color = lerp(pigment(3),pigment(4),smoothstep(-.01,.01,spot));
            }
            else if(k>=12) color = elementPattern(p,k,t);
            return color;
        }
        float4 frag(Data i):SV_Target
        {
            float2 p=i.uv*2-1;
            float r=length(p);
            float aa=max(.002,fwidth(p.x)*.65);
            int k=(int)_Tier;
            float3 ink=.035;
            float3 c=pattern(p,k,_Time.y);
            if(k==8) c=lerp(c,1,smoothstep(.806,.82,r));
            c=lerp(c,ink,smoothstep(.87-aa,.87+aa,r));
            p *= _FaceUVScale.xy;
            float2 e=float2(abs(p.x)-.31,p.y-.05);
            float2 gaze=_Gaze.xy*float2(sign(p.x),1);
            if(_KnockedOut > .5)
            {
                float2 q = abs(e);
                float extent = min(.135, (q.x + q.y) * .5);
                float crossEye = length(q - extent) - .055;
                float lip = length(float2(max(abs(p.x)-.155,0),
                    p.y+.295+min(p.x*p.x,.024)*3.2))-.042;
                float face = min(crossEye,lip);
                if(k==8 || k==15)
                    c=lerp(c,1,mask(face,aa));
                else
                {
                    if(k>=9) c=lerp(c,1,mask(face-.026,aa));
                    c=lerp(c,ink,mask(face,aa));
                }
            }
            else if(k==10)
            {
                float lens=length(max(abs(e)-float2(.15,.065),0))-.065;
                float glasses=min(lens-.055,max(abs(p.x)-.69,abs(e.y-.12)-.04));
                c=lerp(c,ink,mask(glasses,aa));
                float stripe=max(abs(e.x-e.y*.47+.045-.074*gaze.x)-.026,abs(e.y-.043*gaze.y)-.079);
                c=lerp(c,float3(.75,.88,1),mask(max(stripe,lens+.03),aa));
            }
            else
            {
                float anger=k>=12 ? (k-11)*.16 : 0;
                float lid=e.y-.24+anger*(.34-e.x);
                float eye=max(length(e*float2(1,.93))-.19,lid);
                c=lerp(c,ink,mask(eye-.039,aa));
                float2 pupil=e-gaze*.066;
                pupil.y+=anger*.145;
                if(k==11) pupil.x*=2.1;
                float3 iris=lerp(float3(1,1,1),ink,mask(length(pupil)-.109,aa));
                iris=lerp(iris,1,mask(length(pupil-float2(-.026,.045))-.029,aa));
                c=lerp(c,iris,mask(eye,aa));
                float brow=length(float2(max(abs(e.x)-.115,0),e.y-.34-anger*e.x))-.029;
                c=lerp(c,k==8||k==15?float3(1,1,1):ink,mask(brow,aa));
            }
            if(_KnockedOut <= .5)
            {
                float mouth=length(float2(max(abs(p.x)-.13,0),p.y+.31+(k>=12?1:-1)*min(p.x*p.x,.017)*3))-.032;
                c=lerp(c,k==8||k==15?float3(1,1,1):ink,mask(mouth,aa));
            }
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(c);
            #endif
            return float4(c,mask(r-.98,aa));
        }
        ENDCG
    }
 }
}
