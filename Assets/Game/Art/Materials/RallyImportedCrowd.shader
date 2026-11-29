Shader "PoliticiansNeverLie/ImportedInstancedCrowd"
{
    Properties { _BaseMap("Imported palette",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _PoseBlend("Pose blend",Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _PoseBlend;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float3 nextPosition:TEXCOORD1;float3 nextNormal:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half shade:TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;o.positionCS=TransformObjectToHClip(lerp(v.positionOS.xyz,v.nextPosition,_PoseBlend));o.uv=v.uv;
                float3 normal=TransformObjectToWorldNormal(normalize(lerp(v.normalOS,v.nextNormal,_PoseBlend)));
                o.shade=.65h+.35h*saturate(dot(normal,normalize(float3(-.3,.8,.5))));return o;
            }
            half4 Frag(Varyings v):SV_Target { return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb*_BaseColor.rgb*v.shade,1); }
            ENDHLSL
        }
    }
}
