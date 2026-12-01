Shader "HarborGuard/Sunset Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (.88,.39,.22,1)
        _Zenith ("Zenith", Color) = (.025,.055,.13,1)
        _SunStrength ("Sun strength", Float) = 1
        _Night ("Night", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Zenith;
                float _SunStrength, _Night;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.direction=input.positionOS.xyz;return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d=normalize(input.direction);float h=max(0,d.y);
                half3 horizon=_Horizon.rgb, zenith=_Zenith.rgb;
                half3 color=lerp(horizon,zenith,smoothstep(-.02,.82,h));
                color+=horizon*.22*exp(-h*10);

                float3 sunDirection=normalize(float3(-.62,.27,.74));
                float sunDot=saturate(dot(d,sunDirection));
                float sunGlow=pow(sunDot,34)*_SunStrength;
                float sunDisc=smoothstep(.99956,.99982,sunDot)*_SunStrength;
                color+=half3(1.0,.34,.10)*sunGlow*.62;
                color=lerp(color,half3(1.8,1.22,.63),sunDisc);

                float longitude=atan2(d.x,d.z);
                float cloudBand=smoothstep(.035,.12,h)*(1-smoothstep(.42,.70,h));
                float drift=_Time.y*.006;
                float cloudNoise=sin(longitude*8+drift+h*31)+.55*sin(longitude*17-drift*1.7-h*22+1.7)+.26*sin(longitude*31+h*47);
                float clouds=smoothstep(.72,1.34,cloudNoise)*cloudBand;
                half3 cloudColor=lerp(half3(.18,.25,.31),half3(.82,.45,.28),_SunStrength);
                color=lerp(color,cloudColor,clouds*(.16+.12*_SunStrength));

                float2 starCell=floor((d.xz/max(.08,h))*118);
                float starNoise=frac(sin(dot(starCell,float2(12.9898,78.233)))*43758.5453);
                float stars=step(.9935,starNoise)*smoothstep(.10,.55,h)*_Night;
                color+=half3(.58,.76,1.0)*stars;

                float haze=(1-smoothstep(.015,.19,h))*saturate(d.y+.03);
                color+=lerp(half3(.03,.08,.12),half3(.38,.12,.035),_SunStrength)*haze;
                color=lerp(half3(.012,.04,.065),color,smoothstep(-.10,.012,d.y));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
