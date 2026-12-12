sampler2D _DiamondNCE;
sampler2D _MainTex,_Zones,_Packed,_Glow,_NCE,_Ink;
half4 _ChannelA,_ChannelB,_Pattern;
half4 _SourceMetal,_SourceRough,_SourceMix,_SourceTint0,_SourceTint1,_SourceTint2,_SourceTint3;
half _FilmStrength,_CrystalMetal;
half4 _ShadowFillCurve;
half _PartExposure,_ThirdPerson,_AttachmentTint;
half _UsePattern,_RoundRegion;
half _Seed,_Glass,_PreviewStudio;
half4 _CrystalChannels;
samplerCUBE _LocalReflection;
struct Input {float3 worldPos; float3 worldRefl; float3 worldNormal; INTERNAL_DATA
float2 uv_MainTex; float2 uv2_Ink; float3 viewDir;};
float noiseCell(float2 p) {return frac(sin(dot(p,float2(41.29,137.15)))*15612.79);}
void surf(Input IN,inout SurfaceOutputStandardSpecular s) {
    float2 uv=IN.uv_MainTex;
    half4 base=tex2D(_MainTex,uv),z=tex2D(_Zones,uv),p=tex2D(_Packed,uv),e=tex2D(_Glow,uv);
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
    // The source atlas defines each facet in tangent space at the mesh UV.
    float2 diamondXY = tex2D(_DiamondNCE,uv).rg*2-1;
    float3 diamondNormal = normalize(float3(diamondXY,sqrt(saturate(1-dot(diamondXY,diamondXY)))));
    s.Normal=normalize(lerp(s.Normal,diamondNormal,diamondWeight));
    float3 v=normalize(IN.viewDir);float facing=saturate(abs(dot(v,s.Normal)));
    // One complete hue cycle from normal incidence to grazing.
    float angle01 = acos(facing) * .6366197724;
    // UV2.x is the assembled distance from the muzzle, shared by all parts.
    float hue = angle01*.32 + .27 * IN.uv2_Ink.x + (_Seed-.5)*.12*angle01*(1-angle01);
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
    film = lerp(half3(.16,.10,.14),half3(1,.93,.98),film*film*(3-2*film));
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
    body=lerp(body,lerp(lerp(film,half3(1,.93,.95),.61)*(.78+.22*dot(base.rgb,half3(.21,.72,.07))),film,crystal),saturate(metallic*1.4+crystal)); half neutralMetal15921=(1-step(.5h,_UsePattern))*(1-crystal)*metallic;
    half brightness=1.06h-.05h*neutralMetal15921;
    half saturation=(max(body.r,max(body.g,body.b))-min(body.r,min(body.g,body.b)))/max(.025h,max(body.r,max(body.g,body.b)));
    half colorBoost=1+.22h*smoothstep(.12h,.48h,saturation);
    s.Albedo=body*(1-metallic)*colorBoost;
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
    s.Occlusion=p.b;
    // StandardSpecular supplies direct highlights and scene probe reflections.
    // Keep only a faint color reference when the scene has no light.
    half3 readable=metallic*(.001h+.006h*sqrt(saturate(body)));
    readable*=1-.15h*neutral*polished;
    half3 reflection=texCUBE(_LocalReflection,WorldReflectionVector(IN,s.Normal)).rgb;
    half peak=max(reflection.r,max(reflection.g,reflection.b));
    half3 oldFill=metallic*(.035h+.52h*sqrt(saturate(body)))*(.48h+.80h*reflection);
    oldFill*=1-.15h*neutral*polished;
    half3 nWorld=normalize(WorldNormalVector(IN,s.Normal));
    half3 sky=max(ShadeSH9(half4(nWorld,1)),ShadeSH9(half4(0,1,0,1)));
    half skyLuma=max(0,dot(sky,half3(.2126,.7152,.0722)));
    half fill=lerp(.095h,1.h,saturate(sqrt(skyLuma/.30h)));
    half3 mirrorFill=oldFill+reflection*((.13h+.18h*silver)*polished*smoothstep(.45h,.88h,peak));
    s.Albedo*=brightness;
    s.Specular*=brightness;
    s.Emission=lerp(readable,mirrorFill*colorBoost,fill)*brightness+e.rgb*half3(.469995,.708117,.956597)*(.85+.15*cos(6.283185*(dot(uv,float2(.9,1.7))-_Time.y*.32)));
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
    half ink = tex2D(_Ink,uv).r*.94h;
    s.Albedo = lerp(s.Albedo,half3(.81,.85,.89),ink);
    s.Specular = lerp(s.Specular,unity_ColorSpaceDielectricSpec.rgb,ink);
    s.Smoothness = lerp(s.Smoothness,.45h,ink);
    s.Emission *= 1-ink;
    half exposure=_ThirdPerson>1.5h ? .52h : unity_OrthoParams.w>.5h ? .88h : lerp(1.h,.84h,_ThirdPerson);
    exposure*=_PartExposure;
    // Only shape the supplementary fill. Direct lighting and its cast shadows
    // are evaluated separately by StandardSpecular.
    if(_ShadowFillCurve.z<1 && _PreviewStudio<.5h && (unity_OrthoParams.w<.5h || _ThirdPerson>1.5h)){
        half ambient=max(0,dot(ShadeSH9(half4(nWorld,1)),half3(.2126,.7152,.0722)));
        half blend=smoothstep(_ShadowFillCurve.x,_ShadowFillCurve.y,ambient);
        s.Emission*=lerp(_ShadowFillCurve.z,1.h,blend);
    }
    if (_ThirdPerson>1.5h) {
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
    s.Alpha=1;
}
