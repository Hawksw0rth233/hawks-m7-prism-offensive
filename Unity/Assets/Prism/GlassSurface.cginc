        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "PrismShellLight.cginc"
        sampler2D _MainTex, _Zones, _Glow, _NCE, _Ink;
        sampler2D _Prism15921Scene;
        float4 _MainTex_ST;
        float _SourceIOR, _SourceOpacity;
        float4 _ThicknessTint, _Pattern;
        half4 _ShadowFillCurve;
        half _PreviewStudio;
        float _ThirdPerson,_Seed, _SeparatePrint;
        struct Varyings {
            float4 pos:SV_POSITION;
            float2 uv:TEXCOORD0;
            float3 world:TEXCOORD1;
            half3 n:TEXCOORD2;
            half3 t:TEXCOORD3;
            half3 b:TEXCOORD4; float4 grab:TEXCOORD5;
        };
        Varyings vert(appdata_full v) {
            Varyings o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.grab=ComputeGrabScreenPos(o.pos);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
            o.n=UnityObjectToWorldNormal(v.normal);
            o.t=UnityObjectToWorldDir(v.tangent.xyz);
            o.b=cross(o.n,o.t)*v.tangent.w*unity_WorldTransformParams.w;
            return o;
        }
        half3 environmentLight(half3 direction, half fill) {
            half3 probe = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,direction,0),unity_SpecCube0_HDR);
            // Compact inventory scenes may have an unassigned reflection probe.
            half strip = 1-smoothstep(.025,.145,abs(dot(direction,normalize(half3(.49,.78,-.38)))));
            return probe/(1+probe)+half3(.67,.74,.84)*strip*.64*fill;
        }
        half4 frag(Varyings i, fixed facingSign : VFACE):SV_Target {
            float2 uv=i.uv;
            half3 base=tex2D(_MainTex,uv).rgb;
            half3 zone=tex2D(_Zones,uv).rgb;
            half3 emissive=tex2D(_Glow,uv).rgb;
            float2 xy=tex2D(_NCE,uv).rg*2-1;
            half3 plane=normalize(i.n);
            float3 faceNormal=cross(ddy(i.world),ddx(i.world));
            faceNormal*=rsqrt(max(dot(faceNormal,faceNormal),1e-16));
            if(dot(faceNormal,plane)<0)faceNormal=-faceNormal;
            half3 n=normalize(lerp(plane,faceNormal,.30+.40*zone.g)+i.t*xy.x*.72+i.b*xy.y*.72);
            half3 v=normalize(lerp(UnityWorldSpaceViewDir(i.world),UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w));
            n=faceforward(n,-v,n);
            half facing=abs(dot(n,v));
            half rim=pow(1-saturate(facing),2.6);
            half facet=saturate(abs(abs(dot(n,v))-abs(dot(plane,v)))*2.6);
            half3 reflected=reflect(-v,n);
            // The neutral studio reflection remains readable on a transparent UI target.
            half band=pow(saturate(1-abs(dot(reflected,normalize(half3(.32,.88,.35)))-.54)*3),4);
            half3 ambient=max(ShadeSH9(half4(n,1)),0);
            half fill=lerp(smoothstep(.012,.32,dot(ambient,half3(.2126,.7152,.0722))),1,_ThirdPerson>1.5h ? 0 : unity_OrthoParams.w);
            if(_PreviewStudio<.5h && (unity_OrthoParams.w<.5h || _ThirdPerson>1.5h)){
                half light=max(0,dot(ShadeSH9(half4(n,1)),half3(.2126,.7152,.0722)));
                fill*=lerp(_ShadowFillCurve.z,1.h,smoothstep(_ShadowFillCurve.x,_ShadowFillCurve.y,light));
            }
            if(_ThirdPerson>1.5h) fill=max(fill,.32h);
            half localLight=PrismShellLight(_ThirdPerson,_PreviewStudio);
            band*=fill;
            half3 refl=environmentLight(reflected,fill)*localLight;
            // Project a short ray through the shell onto the opaque scene behind it.
            float3 transmitted = refract(-v,n,rcp(max(1.001,_SourceIOR)));
            float thickness = .00395 * (1 + 1.5*facet);
            float4 bent = ComputeGrabScreenPos(UnityWorldToClipPos(i.world+transmitted*thickness));
            float4 straight = ComputeGrabScreenPos(UnityWorldToClipPos(i.world-v*thickness));
            float2 uvScreen = i.grab.xy/i.grab.w + bent.xy/bent.w-straight.xy/straight.w;
            #ifndef PRISM_SURFACE
            half4 behind = tex2D(_Prism15921Scene,saturate(uvScreen));
            #endif
            half f0=pow((_SourceIOR-1)/(_SourceIOR+1),2);
            half fresnel = f0+(1-f0)*pow(1-saturate(facing),5);
            half3 lightDir=normalize(UnityWorldSpaceLightDir(i.world)+half3(.0001,.0002,.0003));
            half glint=pow(saturate(dot(reflected,lightDir)),90);
            half3 surface=refl+band*.17+glint*min(_LightColor0.rgb,2);
            half3 tint=lerp(half3(1,1,1),_ThicknessTint.rgb,rim*_SourceOpacity);
            if(_Pattern.z==16 && _Pattern.w==17)
                tint*=lerp(half3(1,1,1),half3(.97,.90,1),.23h+.45h*rim);
            half flow=.70+.30*cos(6.283185*(dot(uv,float2(.9,1.7))-_Time.y*.32));
            half lineMask=max(emissive.g,emissive.b)*flow;
            half deposit=saturate(dot(base,half3(.2126,.7152,.0722))*.50);
            deposit*=lerp(.1h,.76h,fill)*localLight;
            lineMask*=lerp(.3h,1.h,fill)*lerp(.08h,1.h,localLight);
            half reflectance=saturate(fresnel + .12*facet + .10*band);
            half4 layer=half4(surface*reflectance,reflectance);
            layer=lerp(layer,half4(base,1),deposit);
            layer=lerp(layer,half4(.47,.71,.96,1),lineMask*.35);
            half exposure=_ThirdPerson>1.5h ? .52h : unity_OrthoParams.w>.5h ? .88h : lerp(1.h,.84h,_ThirdPerson);
            layer.rgb*=exposure;
            #ifndef PRISM_SURFACE
                half4 legacy=lerp(half4(surface*fresnel,fresnel),half4(.47,.71,.96,1),lineMask*.18);
                // The following premultiplied pass transmits (1 - layer.a/2).
                // Compensate here so each surface mixes the two finishes at 50:50.
                legacy.rgb*=exposure;
                legacy *= .5/(1-.5*layer.a);
                return legacy + half4(behind.rgb*tint,behind.a)*(1-legacy.a);
            #else
                return layer*.5;
            #endif
        }
