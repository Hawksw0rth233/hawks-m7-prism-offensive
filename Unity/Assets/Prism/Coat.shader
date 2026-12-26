Shader "Hawks/Prism15921/Housing_Icon" {
 Properties {
 _Protect ("Original surface", 2D) = "black" {}
 _MainTex ("Albedo", 2D) = "white" {}
 _OriginalNormal ("Normal", 2D) = "bump" {}
 _OriginalSpec ("Specular", 2D) = "gray" {}
 _Paint ("Finish",Vector)=(1,1,1,1)
 _Band ("Coat",Vector)=(0,40,70,0)
 _PreviewStudio ("Studio",Float)=0
 _ThirdPerson ("Third person",Float)=0
 _SpecialFinish ("Special finish",Float)=0
 _EnvironmentReflection ("Probe weight",Float)=.24
 _LocalReflection ("Prism reflection",Cube)="black" {}
 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 CGPROGRAM
 #pragma target 4.0
 #pragma surface surf PrismMetal fullforwardshadows addshadow
 #include "UnityCG.cginc"
 sampler2D _MainTex, _Protect, _OriginalNormal, _OriginalSpec;
 float4 _Paint, _Band;
 #include "PrismMetalLighting.cginc"
 samplerCUBE _LocalReflection;
 half _PreviewStudio,_ThirdPerson,_SpecialFinish;
 struct Input {
     float2 uv_MainTex;
     float3 worldPos;
     float3 worldRefl;
     float3 worldNormal;
     INTERNAL_DATA
 };
 float coverageAt(float2 uv, float4 src, out float detail) {
    detail=1;

    if (tex2Dlod(_Protect,float4(uv,0,0)).r > .5) return 0;
    float3 rgb=src.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
    rgb=LinearToGammaSpace(rgb);
    #endif
    rgb*=255;
    float y=dot(rgb,float3(.299,.587,.114));
    float hi=max(max(rgb.r,rgb.g),rgb.b), lo=min(min(rgb.r,rgb.g),rgb.b);
    float coverage=smoothstep(1,9,y)*(1-smoothstep(_Band.z-17,_Band.z,y));
    if (_Band.x<.5) {
        coverage*=1-smoothstep(8,17,hi-lo);
    } else {
        float warmth=(rgb.r-rgb.b)/max(1,y);
        float green=(rgb.g-rgb.b)/max(1,y);
        coverage*=smoothstep(.065,.15,warmth)*(1-smoothstep(.56,.73,warmth));
        coverage*=smoothstep(-.09,-.02,green)*(1-smoothstep(.06,.16,(rgb.g-rgb.r)/max(y,1)));
        if (_Band.x>1.5) coverage*=1-smoothstep(.08,.18,green);
    }
    if (coverage<=0) return 0;

    detail=clamp(pow(max(.01,y/_Band.y),.72),.3,1.6);
    return coverage;
 }

 void surf(Input IN, inout SurfaceOutputStandardSpecular s) {
    float2 uv=IN.uv_MainTex;
    float4 src=tex2D(_MainTex,uv);
    half4 spec=tex2D(_OriginalSpec,uv);
    float detail;
    half coverage=coverageAt(uv,src,detail);
    s.Normal=UnpackNormal(tex2D(_OriginalNormal,uv));
    s.Occlusion=1;
    s.Alpha=1;
    float3 v=normalize(UnityWorldSpaceViewDir(IN.worldPos));
    float facing=saturate(abs(dot(v,normalize(WorldNormalVector(IN,s.Normal)))));
    // One complete hue cycle from normal incidence to grazing.
    float angle01 = acos(facing) * .6366197724;
    // All housing islands use one phase, independent of the UV layout.
    bool dualLaser = _SpecialFinish > 1.5;
    float hue = angle01 * (dualLaser ? .32 : 1) + (dualLaser ? .27 : .70) * 0.45;
    // Camera-space direction changes on free look even when the eye position
    // and the weapon transform both stay fixed. Use angular coordinates so
    // the response does not depend on resolution, aspect ratio or zoom.
    float3 eyeRay=normalize(mul(UNITY_MATRIX_V,float4(IN.worldPos,1)).xyz);
    float yaw=atan2(eyeRay.x,max(.0001,-eyeRay.z));
    float pitch=asin(clamp(eyeRay.y,-1,1));
    float3 cameraForward=-UNITY_MATRIX_V[2].xyz;
    float heading=atan2(cameraForward.x,cameraForward.z)*.159154943;
    float elevation=asin(clamp(cameraForward.y,-1,1))*.32;
    hue+=(yaw*.44+pitch*.28+heading+elevation)*(1-unity_OrthoParams.w)*(1-_PreviewStudio)*(_ThirdPerson<.5h);
    half3 film = saturate(abs(frac(hue + float3(0,2.0/3.0,1.0/3.0))*6-3)-1);
    film = film*film*(3-2*film);
    if (dualLaser) film=lerp(half3(.16,.10,.14),half3(1,.93,.98),film);
    else if (_SpecialFinish>.5) film=half3(.52,.29,.41)+film*half3(.47,.59,.54);

    half3 body=(_Paint.w>.5 ? film : _Paint.rgb)*detail*(.52+.48*dot(src.rgb,half3(.21,.72,.07)));
    half metallic=.90, rough=_Paint.w>.5 ? .22 : .16;
    half brightness=_SpecialFinish>.5 ? 1.06 : 1;
    half solidCoat=1-step(.5,_Paint.w);
    half solidDiamond=0, diamondWeight=0;
    half saturation=(max(body.r,max(body.g,body.b))-min(body.r,min(body.g,body.b)))/max(.025h,max(body.r,max(body.g,body.b)));
    half colorBoost=1+.22h*smoothstep(.12h,.48h,saturation);
    // Match the native SPEAR metal's diffuse response without tying it to mirror strength.
    s.Albedo=body*colorBoost*lerp(1.h,.36h,metallic);
    s.Specular=lerp(unity_ColorSpaceDielectricSpec.rgb,body,metallic);
    half polished=smoothstep(.25h,.85h,metallic);
    half chroma=max(body.r,max(body.g,body.b))-min(body.r,min(body.g,body.b));
    half neutral=1-smoothstep(.035h,.18h,chroma);
    s.Smoothness=lerp(1-rough,.985h,polished);
    s.Specular=lerp(s.Specular,lerp(half3(.95,.95,.95),max(body,.18h),1-neutral),polished*.78h);

    half silver=neutral*polished;
    s.Smoothness=lerp(s.Smoothness,.995h,silver);
    s.Specular=lerp(s.Specular,half3(.98,.98,.99),.32h*silver);

    if(_Band.w>.5){
        half coated=1;

        s.Smoothness=lerp(s.Smoothness,.995h,coated);
        s.Specular=lerp(s.Specular,lerp(sqrt(saturate(body)),half3(1,1,1),.32h),coated*.9h);
    }
    // Use the packed roughness to widen the near-perfect mirror lobe.
    // Keep the original facet normals and the polished diamond finish.
    half finishRoughness = clamp(rough,.06h,.24h);
    s.Smoothness = lerp(s.Smoothness, min(s.Smoothness,1-finishRoughness),
                        polished*.25h*(1-diamondWeight));

    half3 reflection=texCUBE(_LocalReflection,WorldReflectionVector(IN,s.Normal)).rgb;
    half peak=max(reflection.r,max(reflection.g,reflection.b));
    half3 oldFill=metallic*(.035h+.52h*sqrt(saturate(body)))*(.48h+.80h*reflection);
    oldFill*=1-.15h*neutral*polished;
    half3 nWorld=normalize(WorldNormalVector(IN,s.Normal));
    half3 sky=max(ShadeSH9(half4(nWorld,1)),ShadeSH9(half4(0,1,0,1)));
    half skyLuma=max(0,dot(sky,half3(.2126,.7152,.0722)));
    // Player previews have no world probe. Keep the directional facet
    // response on both the housing and the receiver, including deferred draws.
    bool characterPreview=_ThirdPerson>1.5h;
    half incidentLight=skyLuma;
    if(!characterPreview && _PreviewStudio<.5h && unity_OrthoParams.w<.5h){
        // In deferred passes per-renderer SH can be absent. Use an independent
        // diffuse sky estimate, never a fixed daylight floor in a dark room.
        half3 ambientSky=max(unity_AmbientSky.rgb,UNITY_LIGHTMODEL_AMBIENT.rgb*.5h);
        half ambientLuma=max(0,dot(ambientSky,half3(.2126,.7152,.0722)));
        half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,half3(0,1,0),5);
        half3 environment=DecodeHDR(probe,unity_SpecCube0_HDR);
        half radiance=dot(environment,half3(.2126,.7152,.0722));
        incidentLight=max(incidentLight,min(.12h,max(ambientLuma,radiance*.35h)));
    }
    half probeLinear=skyLuma;
    #ifdef UNITY_COLORSPACE_GAMMA
    probeLinear=GammaToLinearSpaceExact(skyLuma);
    #endif
    half lit=smoothstep(.003h,.012h,probeLinear);
    half reflectionWeight=saturate(sqrt(skyLuma/.30h));
    half prismIncident=saturate(sqrt(incidentLight/.09h)*smoothstep(0,.006h,incidentLight));
    // A bright outdoor reflection probe may reach into an unlit interior.
    // Gate only the authored fill with local diffuse irradiance, in linear space.
    half localLight=1.h;
    if (!characterPreview && _PreviewStudio<.5h && unity_OrthoParams.w<.5h)
        localLight=smoothstep(.0005h,.012h,probeLinear);

    half3 mirrorFill=oldFill+reflection*((.13h+.18h*silver)*polished*smoothstep(.45h,.88h,peak));
    half midLight=smoothstep(.004h,.045h,skyLuma)*(1-reflectionWeight);
    half3 broadTint=metallic*(.035h+.52h*sqrt(saturate(body)))*.48h*(1-.15h*neutral*polished);
    // Concentrate the existing reflection energy into highlights that move across
    // the mapped facets. The scene lighting below still gates the entire term.
    half3 mirrorTint=lerp(sqrt(saturate(body)),half3(1,1,1),.24h+.40h*solidDiamond);
    half3 focused=reflection*mirrorTint*(.55h+.85h*solidDiamond);
    mirrorFill=lerp(mirrorFill,mirrorFill*(.78h-.26h*solidDiamond)+focused,solidCoat);
    half3 reflectedLight=mirrorFill*lerp(saturate(skyLuma),reflectionWeight,lerp(.3065h,1.h,lit))
        +broadTint*midLight*lit;
    if(characterPreview)
        reflectedLight=mirrorFill;
    else if(_PreviewStudio<.5h && unity_OrthoParams.w<.5h)
    {
        reflectedLight=max(reflectedLight,mirrorFill*prismIncident)*localLight;
        // Give deferred direct lights a diffuse response even if both probes are missing.
        s.Albedo=max(s.Albedo,body*colorBoost*.55h*metallic);
    }
    s.Albedo*=brightness;
    s.Specular*=brightness;
    // Keep the broad tinted response between highlights when the probe is lit.
    s.Emission=reflectedLight*colorBoost*brightness;
    if(_PreviewStudio>.5h){
        // Preview cameras have no reliable scene light probe.
        half studioLight=.25h+.18h*saturate(dot(s.Normal,normalize(half3(.4,.65,1))));
        half3 diffuseFill=body*studioLight*(1-metallic);
        half3 reflectedFill=metallic*sqrt(saturate(body))*(.18h+.42h*reflection);
        half3 previous=max(s.Emission,mirrorFill*colorBoost*brightness);
        half3 latest=max(s.Emission,(mirrorFill+diffuseFill+reflectedFill)*colorBoost*brightness);
        s.Emission=lerp(previous,latest,.60h);
    }
    // EFT photographs inventory icons with an orthographic camera. It assigns
    // the preview layer immediately before capture, after the model was bound.
    if(unity_OrthoParams.w>.5h && _ThirdPerson<1.5h){
        half key=.65h+.35h*saturate(dot(nWorld,normalize(half3(.35,.8,.45))));
        half3 iconFill=(.065h+.29h*sqrt(saturate(body)))*key;
        s.Emission=max(s.Emission,iconFill);
    }

    s.Albedo=lerp(src.rgb,s.Albedo,coverage);
    s.Specular=lerp(lerp(.025,.14,spec.rgb),s.Specular,coverage);
    s.Smoothness=lerp(lerp(.22,.58,spec.a),s.Smoothness,coverage);
    s.Emission*=coverage;
 }
 ENDCG
 }
 Fallback Off
}
