Shader "Hawks/Prism15921/Pulse" {
Properties { _MainTex ("Original FX map",2D)="white" {} _MaskMode ("Packed mask",Float)=0
_DstBlend ("Destination blend",Float)=1
_Smoke ("Volumetric sprite",Float)=0
_Channel ("Opacity channel",Vector)=(0,0,0,1)
_UseChannel ("Use configured opacity",Float)=0
_Inverse ("Invert",Float)=0
_Background ("Mask background",Float)=0
_Tiles ("Sprite tiles",Vector)=(1,1,0,0) }
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Blend SrcAlpha [_DstBlend]
Cull Off Lighting Off ZWrite Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;float _Smoke,_MaskMode,_UseChannel,_Inverse,_Background;float4 _Tiles,_Channel;
struct V { float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
struct O { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
O vert(V v){O o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
fixed4 frag(O i):SV_Target{
 float4 t=tex2D(_MainTex,i.uv);
 float a=dot(t,_Channel);a=lerp(a,1-a,_Inverse);
 a=saturate((a-_Background)/max(.01,1-_Background));
 float2 local=frac(i.uv*_Tiles.xy)*2-1;
 float fade=1-smoothstep(.77,1,length(local));
 float mask=lerp(lerp(t.a,max(t.r,t.g),_MaskMode),a*fade,_UseChannel);
 float detail=saturate(dot(t.rgb,float3(.30,.55,.15)));
 float3 tint=i.color.rgb/(1+.5*max(i.color.r,max(i.color.g,i.color.b)));
 float shade=lerp(.30+.70*sqrt(max(detail,a)),.20+.55*detail,_Smoke);
 return fixed4(tint*shade,mask*i.color.a*lerp(.82,.53,_Smoke));
}
ENDCG } } }
