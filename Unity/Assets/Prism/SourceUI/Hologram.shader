Shader "Hawks/Prism/OriginalUI_Icon" {
Properties {
_MainTex ("Source atlas",2D)="black"{}
_Color ("UI color",Vector)=(.407737,.791025,1,3)
_Kind ("Slot",Float)=0
_ScreenNumber ("Upper screen number",Float)=-1
_Count ("Magazine count",Float)=0
_RPM ("Rate",Float)=0
_Auto ("Automatic",Float)=0
_State ("Reload state",Float)=0
_Elapsed ("Track time",Float)=0
}
SubShader {Tags {"Queue"="Transparent+12" "RenderType"="Transparent"}
Pass {Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
sampler2D _MainTex;float4 _MainTex_TexelSize;float4 _Color;float _Kind,_ScreenNumber,_Count,_Auto,_State,_Elapsed,_RPM;
struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 aux:TEXCOORD1;};
struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 aux:TEXCOORD1;};
Output vert(Input v){Output o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.aux=v.aux;return o;}
// Derive the footprint inside a tile. Adjacent animated frames and digit
// indices must not influence the texture mip level at a glyph boundary.
half3 sampleTile(float2 uv,float2 tile,float2 grid){
    float2 inset=.5*_MainTex_TexelSize.xy*grid;
    float2 pos=(tile+clamp(uv,inset,1-inset))/grid;
    float2 footprint=uv/grid*float2(1,-1);
    return tex2Dgrad(_MainTex,float2(pos.x,1-pos.y),ddx(footprint)*.72,ddy(footprint)*.72).rgb;
}
half4 frag(Output i):SV_Target{
 float2 uv=saturate(i.uv);float channel=0;float cells=5;
 float frame=0;float value=0;
 if(_Kind==1){
    float lane=min(8,floor(saturate(i.aux.x)*9));
    float digit=lane==5?floor(_Count/10):lane==6?fmod(_Count,10):lane==2?floor(_RPM/100)%10:lane==3?floor(_RPM/10)%10:lane==4?fmod(_RPM,10):0;
    uv=saturate(uv*float2(1.22,1.365)-float2(.168,.22));
    if(_ScreenNumber>=0){
        digit=i.aux.x<.5 ? floor(_ScreenNumber/10)%10 : fmod(_ScreenNumber,10);

    }
    value=sampleTile(uv,float2(digit,0),float2(10,1)).r;
 }else{
    if(_Kind==2){
        cells=3;channel=1;
        int group=(int)floor(saturate(i.aux.x)*5);
        frame=group==2?(_Auto>.5?0:1):group==3?4:group==4?5:3;
    }else{
        if(_Kind==3)cells=6;
        channel=(_Kind==4)?(_State==2?2:1):(_Kind==0?_State:0);
        float time=max(0,_Elapsed)*.0625/.1;
        float progress=(_State==0)?min(time,.99999):frac(time);
        frame=floor(progress*cells*cells);
    }
    half3 sample=sampleTile(uv,float2(fmod(frame,cells),floor(frame/cells)),float2(cells,cells));
    value=channel==0?sample.r:channel==1?sample.g:sample.b;
 }
 float edge=lerp(1.32,1.0,saturate(fwidth(value)*2));
 value=saturate((value-.45)*edge+.45);
 clip(value-.005);
 return half4(_Color.rgb,saturate(value*_Color.a));
}
ENDCG
}}
}
