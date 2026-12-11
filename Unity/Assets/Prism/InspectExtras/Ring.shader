Shader "Hawks/Prism/RingLabel" {
Properties {_MainTex("Label",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)}
SubShader{Tags{"Queue"="Transparent+12" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass{CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;float4 _Color;
float4 frag(v2f_img i):SV_Target{return float4(_Color.rgb,tex2D(_MainTex,i.uv).a*_Color.a);}
ENDCG
}}}
