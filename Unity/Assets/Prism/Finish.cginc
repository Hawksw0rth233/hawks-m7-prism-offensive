
sampler2D _DiamondNCE;
sampler2D _MainTex,_Zones,_Packed,_Glow,_NCE,_Ink;
half4 _ChannelA,_ChannelB,_Pattern;
half4 _SourceMetal,_SourceRough,_SourceMix,_SourceTint0,_SourceTint1,_SourceTint2,_SourceTint3;
half _FilmStrength,_CrystalMetal;
half4 _ShadowFillCurve;
half _PartExposure,_ThirdPerson,_AttachmentTint;
half _SpecialFinish;
half _UsePattern,_RoundRegion;
half _Seed,_Glass,_PreviewStudio;
half4 _CrystalChannels;
samplerCUBE _LocalReflection;
#include "BrilliantCut.cginc"
#include "DiamondFacets.cginc"
struct Input {float3 worldPos; float3 worldRefl; float3 worldNormal; INTERNAL_DATA
float2 uv_MainTex; float2 uv2_Ink; float3 viewDir;
#ifdef PRISM_XM157
    float2 ocular;
#endif
};
float noiseCell(float2 p) {return frac(sin(dot(p,float2(41.29,137.15)))*15612.79);}
void surf(Input IN,inout SurfaceOutputStandardSpecular s) {
    float2 uv=IN.uv_MainTex;
    half4 base=tex2D(_MainTex,uv),z=tex2D(_Zones,uv),p=tex2D(_Packed,uv),e=tex2D(_Glow,uv);
#ifdef PRISM_XM157
    // UV regions stay identical across bronze, black and FDE.
    // The upper ocular is one bronze shell. Fade the paint mask at its underside.
    half top = smoothstep(.039, .044, IN.ocular.y);
    p.r *= 1 - top * smoothstep(.064, .068, IN.ocular.x);
    half lettering=p.g;
    base.rgb=p.bbb;
    p.gb=half2(.22h,1.h);
#endif
    float2 nxy=tex2D(_NCE,uv).rg*2-1;
    if(_AttachmentTint>1.5)nxy=0;
    float3 normal=normalize(float3(nxy,sqrt(saturate(1-dot(nxy,nxy)))));
    float crystal=saturate(dot(z,_CrystalChannels));
    if(_RoundRegion>=0)crystal=z.a;
    float3 facet=normalize(float3(nxy*1.22,normal.z));
    s.Normal=normalize(lerp(normal,facet,crystal));
    half primaryWeight=1-smoothstep(.15,.85,z.g);
    half coatedArea=saturate(max(crystal,max(z.r,z.g)));
    if (_RoundRegion>=0) { primaryWeight=1; coatedArea=crystal; }
    if (_AttachmentTint>.5) { primaryWeight=_AttachmentTint>1.5 ? 0 : saturate(max(p.r,z.g)); coatedArea=1; }
    half diamondWeight=coatedArea*lerp(abs(_Pattern.y-1)<.1 ? 1 : 0,abs(_Pattern.x-1)<.1 ? 1 : 0,primaryWeight);
#ifdef PRISM_TUBE
    diamondWeight = 0;
#endif
    // Preserve the original machined detail beneath the faceted finish.
    float2 diamondXY = tex2D(_DiamondNCE,uv).rg*2-1;
    float3 diamondNormal = normalize(float3(diamondXY,sqrt(saturate(1-dot(diamondXY,diamondXY)))));
    // Keep the source facet boundaries and steepen only the solid diamond finish.
    half solidPattern = step(.5h,_UsePattern)*step(_Pattern.z,12.h)*step(_Pattern.w,12.h)*step(_SpecialFinish,.01h);
    half solidDiamond = diamondWeight*solidPattern;
    // Template 15915 is the white reference. Film finishes use the authored crystal mask.
    bool coloredCut = abs(_Pattern.x-1)<.1 && abs(_Pattern.z-2)>.1;
    if (coloredCut && _UsePattern<.5h && _AttachmentTint<.5h)
        diamondWeight=saturate(crystal);
    half cutProfile=coloredCut ? 1.h : solidPattern;
    diamondNormal=normalize(float3(diamondNormal.xy*(1+1.15h*cutProfile),diamondNormal.z));
    // Broad cutting planes carry the reflection. The original relief adds a fine bevel.
    float3 broadFacet=PrismDiamondNormal(float3(0,0,1),uv*.42,1);
    diamondNormal=normalize(float3(broadFacet.xy+diamondNormal.xy*.09,broadFacet.z));
    s.Normal=normalize(lerp(s.Normal,diamondNormal,diamondWeight));

#ifdef PRISM_XM157
    s.Normal=normalize(lerp(UnpackNormal(tex2D(_OriginalNormal,uv)),s.Normal,diamondWeight));
#endif
    float3 v=normalize(IN.viewDir);float facing=saturate(abs(dot(v,s.Normal)));
    // One complete hue cycle from normal incidence to grazing.
    float angle01 = acos(facing) * .6366197724;
    // UV2.x is the assembled distance from the muzzle, shared by all parts.
    bool dualLaser = _SpecialFinish > 1.5;
    float hue = angle01 * (dualLaser ? .32 : 1) + (dualLaser ? .27 : .70) * IN.uv2_Ink.x + (_Seed-.5)*.12*angle01*(1-angle01);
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
    half4 weights=saturate(z)*_SourceMix;
    half total=dot(weights,half4(1,1,1,1));
    weights/=max(1,total);
    half remainder=1-saturate(total);
    half metallic=saturate(remainder*p.r+dot(weights,_SourceMetal));
    half rough=saturate(remainder*p.g+dot(weights,_SourceRough));
    half3 tint=remainder+weights.r*_SourceTint0.rgb+weights.g*_SourceTint1.rgb+
                        weights.b*_SourceTint2.rgb+weights.a*_SourceTint3.rgb;
    half3 body=base.rgb*tint;
    half laserMetal=0;
    if(_UsePattern>.5){
        half blend=smoothstep(.15,.85,z.g);
        half3 primary=_Pattern.z==13 ? film : _ChannelA.rgb;
        half3 secondary=_Pattern.w==13 ? film : _ChannelB.rgb;
        half coverage=saturate(max(crystal,max(z.r,z.g)));
        half3 selected=lerp(primary,secondary,blend);
        half material=lerp(_Pattern.x,_Pattern.y,step(.5,blend));
        body=lerp(body,selected*(.42+.58*dot(base.rgb,half3(.21,.72,.07))),coverage);
        // Laser retains the imported surface PBR. Precious metal uses the
        // polished metallic parameters stored on the source mask channels.
        if(material==2 || material==3){
            metallic=lerp(metallic,_SourceMetal.a,coverage);
            rough=lerp(rough,_SourceRough.a,coverage);
        }
        if(material==2)laserMetal=coverage;
    }else{
        body=lerp(body,lerp(tint,film,saturate(_FilmStrength+.25)),crystal);
        metallic=lerp(metallic,_CrystalMetal,crystal);
    }
    if(_RoundRegion>=0){
        half3 primary=_Pattern.z==13?film:_ChannelA.rgb;
        half3 roundColor=_UsePattern>.5?primary:film;
        body=lerp(base.rgb*tint,roundColor*(.72+.28*dot(base.rgb,half3(.21,.72,.07))),crystal);
        metallic=lerp(p.r,_CrystalMetal,crystal);
    }
    if(_AttachmentTint>.5){
        half3 primary = _Pattern.z==13 ? film : _ChannelA.rgb;
        half3 secondary = _Pattern.w==13 ? film : _ChannelB.rgb;
        if(_UsePattern<.5){primary=film; secondary=half3(.78,.81,.84);}
        // The original Hydra coverage isolates hardware. Paint the complementary
        // body with channel B while keeping that hardware on channel A.
        half hardware=saturate(max(p.r,z.g));
        half3 finishColor=_AttachmentTint>1.5 ? secondary : lerp(secondary,primary,hardware);
        body=finishColor*(.52+.48*dot(base.rgb,half3(.21,.72,.07)));
        metallic=.90;rough=.22;
    }
    half solidCoat = coatedArea*solidPattern;
    metallic=lerp(metallic,max(metallic,.88h),solidCoat);
    rough=lerp(rough,min(rough,.16h),solidCoat);
    half neutralMetal15921=(1-step(.5h,_UsePattern))*(1-crystal)*metallic;
    half brightness=1-.30h*neutralMetal15921;
    if (_SpecialFinish>.5) {
        half3 secondary = dualLaser ? lerp(film,half3(1,.93,.95),.61) : half3(.98,.56,.65);
        half detail=.78+.22*dot(base.rgb,half3(.21,.72,.07));
        half primaryMask=_AttachmentTint>1.5 ? 0 : _AttachmentTint>.5 ? saturate(max(p.r,z.g)) : crystal;
        body=lerp(body,lerp(secondary*detail,film,primaryMask),saturate(metallic*1.4+crystal));
        brightness=1.06h-.05h*neutralMetal15921;
    }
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
    s.Specular=lerp(s.Specular,body,laserMetal*metallic);
    half silver=neutral*polished;
    s.Smoothness=lerp(s.Smoothness,.995h,silver);
    s.Specular=lerp(s.Specular,half3(.98,.98,.99),.32h*silver);
    s.Smoothness=lerp(s.Smoothness,1-rough,laserMetal);
    if(_Pattern.z==16 && _Pattern.w==17){
        half coated=saturate(max(crystal,max(z.r,z.g)));
        if(_AttachmentTint>.5 || _RoundRegion>=0)coated=1;
        s.Smoothness=lerp(s.Smoothness,.995h,coated);
        s.Specular=lerp(s.Specular,lerp(sqrt(saturate(body)),half3(1,1,1),.32h),coated*.9h);
    }
    // Use the packed roughness to widen the near-perfect mirror lobe.
    // Keep the original facet normals and the polished diamond finish.
    half finishRoughness = clamp(rough,.06h,.24h);
    s.Smoothness = lerp(s.Smoothness, min(s.Smoothness,1-finishRoughness),
                        polished*.25h*(1-diamondWeight));
    s.Occlusion=p.b;
    half3 reflection=texCUBE(_LocalReflection,WorldReflectionVector(IN,s.Normal)).rgb;
    half peak=max(reflection.r,max(reflection.g,reflection.b));
    half3 oldFill=metallic*(.035h+.52h*sqrt(saturate(body)))*(.48h+.80h*reflection);
    oldFill*=1-.15h*neutral*polished;
    half3 nWorld=normalize(WorldNormalVector(IN,s.Normal));
    half3 sky=max(ShadeSH9(half4(nWorld,1)),ShadeSH9(half4(0,1,0,1)));
    half skyLuma=max(0,dot(sky,half3(.2126,.7152,.0722)));
    // Player previews have no world probe. Keep the directional facet
    // response on both the housing and the receiver, including deferred draws.
    // The Strike stock opts out via the unused fourth component of its fill curve.
    bool originalFill=_ShadowFillCurve.w>.5h;
    bool characterPreview=_ThirdPerson>1.5h && !originalFill;
    half incidentLight=skyLuma;
    if(!originalFill && !characterPreview && _PreviewStudio<.5h && unity_OrthoParams.w<.5h){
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
    half prismIncident=originalFill ? reflectionWeight : saturate(sqrt(incidentLight/.09h)*smoothstep(0,.006h,incidentLight));
    // A bright outdoor reflection probe may reach into an unlit interior.
    // Gate only the authored fill with local diffuse irradiance, in linear space.
    half localLight=1.h;
    if (!originalFill && !characterPreview && _PreviewStudio<.5h && unity_OrthoParams.w<.5h)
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
    else if(!originalFill && _PreviewStudio<.5h && unity_OrthoParams.w<.5h)
    {
        reflectedLight=max(reflectedLight,mirrorFill*prismIncident)*localLight;
        // Give deferred direct lights a diffuse response even if both probes are missing.
        s.Albedo=max(s.Albedo,body*colorBoost*.55h*metallic);
    }
    s.Albedo*=brightness;
    s.Specular*=brightness;
    // Keep the broad tinted response between highlights when the probe is lit.
    s.Emission=reflectedLight*colorBoost*brightness+e.rgb*lerp(.08h,1.h,localLight)*half3(.469995,.708117,.956597)*(.85+.15*cos(6.283185*(dot(uv,float2(.9,1.7))-_Time.y*.32)));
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
#ifndef PRISM_TUBE
    UNITY_BRANCH if (diamondWeight > .001h && (_UsePattern > .5h || coloredCut)) {
        float3 n = normalize(s.Normal);
        float3 T = normalize(WorldNormalVector(IN,float3(1,0,0)));
        float3 B = normalize(WorldNormalVector(IN,float3(0,1,0)));
        float3 N = normalize(WorldNormalVector(IN,float3(0,0,1)));
        // Project the mapped facet onto the closed gemstone before tracing inside it.
        float entry=1e5;
        [loop] for(int j=0;j<CutCount;j++){
            float denom=dot(n,CutPlanes[j].xyz);
            if(denom>.0001) entry=min(entry,CutPlanes[j].w/denom);
        }
        float3 ior=float3(2.37,2.42,2.49), light, bounceCount;
        [unroll] for(int k=0;k<3;k++){
            float3 channel=float3(k==0,k==1,k==2);
            light[k]=traceCut(n*(entry-.003),refract(-v,n,1/ior[k]),ior[k],channel,T,B,N,bounceCount[k]);
        }
        float fres=.172+.828*pow(1-saturate(dot(v,n)),5);
        float glint=illumination(WorldReflectionVector(IN,n),float3(.21,.72,.07));
        half3 fire=.10+.88*sqrt(saturate(lerp(light,glint.xxx,fres)));
        half incident=(_PreviewStudio>.5 || unity_OrthoParams.w>.5)?1:(characterPreview ? 1.h : prismIncident*localLight);
        if(coloredCut){
            // Thin pigment over a closed optical volume. Mix radiance, never layer RGB film
            // on top of dispersion. Keep opaque depth so the back wall cannot show through.
            half3 dye=saturate(_UsePattern>.5h ? _ChannelA.rgb : film);
            half detail=.42h+.58h*dot(base.rgb,half3(.21h,.72h,.07h));
            half3 whiteFire=fire*lerp(sqrt(saturate(detail)),1.h,.18h);
            half travel=saturate(dot(bounceCount,float3(.08333,.08333,.08333)));
            half scatter=lerp(.35h,.85h,travel);
            half diffuse=dot(whiteFire,half3(.21,.72,.07))*scatter;
            half opacity=.16h*(1-fres);
            // Absorb only the neutral part along the internal path. The RGB
            // differences from dispersion and the surface glint stay intact.
            half3 incoming=lerp(diffuse.xxx,whiteFire,.88h);
            half neutral=min(incoming.r,min(incoming.g,incoming.b));
            half3 hueFilter=dye/max(.001h,max(dye.r,max(dye.g,dye.b)));
            half absorption=lerp(.30h,.49h,travel)*(1-fres);
            half3 transmitted=incoming-neutral*absorption*(1.h-hueFilter);
            half w=saturate(diamondWeight);
            s.Emission=lerp(s.Emission,transmitted*incident,w);
            s.Albedo=lerp(s.Albedo,detail*dye*opacity,w);
            s.Specular=lerp(s.Specular,half3(.172h,.172h,.172h),w);
            body=lerp(body,lerp(detail.xxx,dye,opacity),w);
        }else{
            half3 gem=fire*lerp(sqrt(saturate(body)),1,.18);
            s.Emission=lerp(s.Emission,gem*incident*brightness,diamondWeight*.88);
        }
        s.Smoothness=lerp(s.Smoothness,.97,diamondWeight);
    }
#endif
#ifdef PRISM_XM157
    half ink=lettering;
    s.Albedo=lerp(s.Albedo,half3(1,1,1),ink);
#else
    half ink = tex2D(_Ink,uv).r*.94h;
    s.Albedo = lerp(s.Albedo,half3(.81,.85,.89),ink);
#endif
    s.Specular = lerp(s.Specular,unity_ColorSpaceDielectricSpec.rgb,ink);
    s.Smoothness = lerp(s.Smoothness,.45h,ink);
    s.Emission *= 1-ink;
    half exposure=_ThirdPerson>1.5h ? (originalFill ? .52h : .84h) : unity_OrthoParams.w>.5h ? .88h : lerp(1.h,.84h,_ThirdPerson);
    exposure*=_PartExposure;
    // Only shape the supplementary fill. Direct lighting and its cast shadows
    // are evaluated separately by StandardSpecular.
    if(_ShadowFillCurve.z<1 && _PreviewStudio<.5h && (unity_OrthoParams.w<.5h || _ThirdPerson>1.5h) && !characterPreview){
        half ambient=originalFill ? max(0,dot(ShadeSH9(half4(nWorld,1)),half3(.2126,.7152,.0722))) : incidentLight;
        half blend=smoothstep(_ShadowFillCurve.x,_ShadowFillCurve.y,ambient);
        s.Emission*=lerp(_ShadowFillCurve.z,1.h,blend);
    }
    if (originalFill && _ThirdPerson>1.5h) {
        // Broad studio bounce reveals the shape even when a reflection probe
        // is black. Limit its contribution to faces with little existing fill.
        half facingSky=.5h+.5h*nWorld.y;
        half3 studioTint=lerp(sqrt(saturate(body)),s.Specular,.42h);
        half3 bounce=(.10h+.60h*studioTint)*(.60h+.40h*facingSky);
        #ifndef UNITY_COLORSPACE_GAMMA
        bounce=GammaToLinearSpace(bounce);
        #endif
        half3 existing=.40h*s.Emission;
        s.Emission=max(existing,bounce*lerp(.25h,1.h,metallic)*(1-ink));
    }
    s.Emission*=exposure;
    s.Albedo*=exposure;
    s.Specular*=exposure;
#ifdef PRISM_TUBE
    // Only housing material slots use this shader. Retain the original relief.
    s.Normal = UnpackNormal(tex2D(_OriginalNormal,uv));
#endif
    s.Alpha=1;
}
