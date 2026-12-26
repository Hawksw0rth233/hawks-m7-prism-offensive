Shader "Hawks/Prism15921/Glass_Icon" {
Properties {
_ShadowFillCurve ("Shadow fill curve",Vector)=(0.015,0.30,0.70,0)
_PreviewStudio ("Preview studio",Float)=0
_ThirdPerson ("Third-person model",Float)=0
_SourceIOR ("IOR", Float)=1.3
_SourceOpacity ("Opacity",Float)=0.6
_Pattern ("Receiver finish channels",Vector)=(0,0,0,0)
_ThicknessTint ("Thickness color",Vector)=(.307,.417,.521,1)
_MainTex ("Albedo",2D)="white" {}
_NCE ("Packed surface normals",2D)="bump" {}
_Zones ("Finish mask",2D)="black" {}
_Packed ("Metal roughness occlusion",2D)="white" {}
_Glow ("Emissive mask",2D)="black" {}
_Ink ("Printed markings",2D)="black" {}
_KillRecord ("Kill record",Float)=-1
_KillDigits ("Record digits",2D)="black"{}
_SeparatePrint ("Separate surface print",Float)=0
_Seed ("Instance seed",Float)=0
_Glass ("Glass",Float)=1
}
SubShader {
    Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
    GrabPass { "_Prism15921Scene" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        Cull Back
        ZWrite Off
        Blend One Zero
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "GlassSurface.cginc"
        ENDCG
    }
    Pass {
        Name "GLASS_SURFACE"
        Tags { "LightMode"="Always" }
        Cull Back
        ZWrite Off
        Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #define PRISM_SURFACE
        #include "GlassSurface.cginc"
        ENDCG
    }
    Pass {
        Name "SURFACE_PRINT"
        Cull Back
        ZWrite Off
        ZTest LEqual
        Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _Ink, _MainTex;
        float4 _MainTex_ST;
        #include "PrismShellLight.cginc"
        half _ThirdPerson,_PreviewStudio;
        half _SeparatePrint;
        float _KillRecord;
        sampler2D _KillDigits;
        struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        V vert(appdata_base v){
            V o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
            return o;
        }
        half4 frag(V i):SV_Target {
            half printLight=lerp(.08h,1.h,PrismShellLight(_ThirdPerson,_PreviewStudio));
            // Bounds of the red inscription within the source receiver albedo.
            float2 panel=(float2(i.uv.x,1-i.uv.y)*720-float2(461,205))/float2(53,17);
            if(_KillRecord>=0 && all(panel>=0) && all(panel<=1)){
                float places=max(2,floor(log10(max(1,_KillRecord))+.00001)+1);
                float column=min(panel.x,.99999)*places;
                float digit=fmod(floor(_KillRecord/pow(10,places-1-floor(column))),10);
                float glyph=tex2D(_KillDigits,float2((digit+clamp(frac(column),.01,.99))*.1,1-panel.y)).r;
                return half4(lerp(half3(.037,.037,.037),half3(.86,.88,.90),glyph)*printLight,1);
            }
            half coverage=saturate(tex2D(_Ink,i.uv).r*1.28h)*_SeparatePrint;
            clip(coverage-.001h);
            half3 base=tex2D(_MainTex,i.uv).rgb;
            half3 color=lerp(half3(.58,.68,.77),half3(.91,.94,.98),base.g);
            color=lerp(color,half3(.91,.07,.08),saturate((base.r-base.g)*4));
            return half4(color*coverage*printLight,coverage);
        }
        ENDCG
    }
}
Fallback Off
}
