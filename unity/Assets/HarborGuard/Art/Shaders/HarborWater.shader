Shader "HarborGuard/Harbor Water"
{
    Properties { _StageTint ("Stage tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _StageTint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; half fog : TEXCOORD1; float3 viewDir : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings o;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(input.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.positionCS.z);o.viewDir=GetWorldSpaceViewDir(o.world);return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p=input.world.xz;
                float wave=sin(p.y*3.8+p.x*.75+_Time.y*.72)+.42*sin(p.y*10.5-p.x*1.8-_Time.y*.5);
                float crossWave=sin(p.x*6.2+p.y*.4+_Time.y*.34);
                float ripple=smoothstep(.58,1.3,wave+crossWave*.18);
                float fresnel=pow(1-saturate(normalize(input.viewDir).y),3);
                half3 color=lerp(half3(.035,.14,.20),half3(.13,.34,.39),ripple*.72+fresnel*.18);
                float reflection=exp(-abs(p.x+12)*.08)*smoothstep(.42,1.25,wave);
                color+=half3(.62,.25,.08)*reflection*(.42+.58*fresnel);
                float sparkle=smoothstep(.975,1,sin(p.x*18+p.y*5-_Time.y*1.7)*sin(p.y*14-_Time.y));
                color+=half3(.42,.62,.62)*sparkle*.28;
                return half4(MixFog(color*_StageTint.rgb,input.fog),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
