// The native inventory renderer keeps shaders with _Icon in their name.
Shader "Hawks/Prism15921/Xm157_Icon" {
Properties {
_EnvironmentReflection ("Environment reflections", Range(0,1)) = 0.24
[HideInInspector] _PrismRainCurveRevision ("Rain curve revision",Float)=1
_ShadowFillCurve ("Shadow fill: low lux, high lux (relative), minimum multiplier",Vector)=(0.015,0.30,0.70,0)
_PartExposure ("Part exposure",Range(0,1))=1
_ThirdPerson ("Third-person model",Float)=0
_AttachmentTint ("Attachment channel",Float)=0
_PreviewStudio ("Preview studio",Float)=0
_SourceMetal ("_SourceMetal",Vector)=(1,1,1,1)
_SourceRough ("_SourceRough",Vector)=(1,1,1,1)
_SourceMix ("_SourceMix",Vector)=(1,1,1,1)
_SourceTint0 ("_SourceTint0",Vector)=(1,1,1,1)
_SourceTint1 ("_SourceTint1",Vector)=(1,1,1,1)
_SourceTint2 ("_SourceTint2",Vector)=(1,1,1,1)
_SourceTint3 ("_SourceTint3",Vector)=(1,1,1,1)
_FilmStrength ("Iridescence", Float)=0.5
_CrystalMetal ("Crystal metal", Float)=0.7
_OriginalNormal ("Original normal",2D)="bump" {}
_MainTex ("Albedo",2D)="white" {}
_DiamondNCE ("Source diamond facet normals",2D)="gray" {}
_NCE ("Packed surface normals",2D)="bump" {}
_Zones ("Finish mask",2D)="black" {}
_Packed ("Metal roughness occlusion",2D)="white" {}
_Glow ("Emissive mask",2D)="black" {}
_Ink ("Printed markings",2D)="black" {}
_LocalReflection ("Polished metal reflections",Cube)="black" {}
_ChannelA ("Primary tint",Color)=(1,1,1,1)
_ChannelB ("Secondary tint",Color)=(1,1,1,1)
_Pattern ("Materials and colors",Vector)=(0,0,0,0)
_RoundRegion ("Cartridge region",Float)=-1
_SpecialFinish ("Special finish",Float)=0
_UsePattern ("Use template",Float)=0
_Seed ("Instance seed",Float)=0
_CrystalChannels ("Crystal coverage RGBA",Vector)=(0,0,0,0)
_Glass ("Glass",Float)=0
[HideInInspector] _IdleRotations ("Idle tracks",2D)="black" {}
_Holo ("Floating lettering",Float)=0
}
SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry"  }
CGPROGRAM
#pragma surface surf PrismMetal fullforwardshadows addshadow vertex:XmVertex
#pragma target 4.0
#include "PrismMetalLighting.cginc"
#define PRISM_XM157
sampler2D _OriginalNormal;
#include "Finish.cginc"

void XmVertex(inout appdata_full v, out Input o)
{
    UNITY_INITIALIZE_OUTPUT(Input, o);
    o.ocular = v.vertex.yz;
}
ENDCG
}
Fallback "Diffuse"
}
