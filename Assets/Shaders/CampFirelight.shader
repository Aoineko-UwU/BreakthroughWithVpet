Shader "Breakthrough/Camp/Sprite Firelight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FireStrength ("Fire bounce", Range(0,2)) = 1
        [HideInInspector] _CampLight ("Night, noon, flicker", Vector) = (0,0,1,0)
        [HideInInspector] _CampSpace ("Fire position and scale", Vector) = (3.33,-2.92,24,24)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _FireStrength;
                float4 _CampSpace;
                half4 _CampLight;
            CBUFFER_END
            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 fromFire : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings Vertex(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.fromFire = (world.xy - _CampSpace.xy) * _CampSpace.zw;
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                half night = _CampLight.x;
                half noon = _CampLight.y;
                half3 twilight = half3(.94, .755, .714);
                half3 moonlight = half3(.39, .455, .72);
                half3 ambient = lerp(lerp(twilight, moonlight, night), half3(.96, .985, 1), noon);
                half baseShade = lerp(.82, 1, smoothstep(-6.0, 9.0, i.fromFire.y));
                half3 shaded = ink.rgb * (ambient * baseShade);
                // The fire reaches the near edge of the blanket and face. Preserve dark linework.
                half reach = 1 - smoothstep(5.0, 101.0, length(i.fromFire));
                half bounce = reach * _CampLight.z * _FireStrength * (1 - .8 * noon);
                shaded += (ink.rgb * half3(.64,.235,.055) + half3(.031,.008,.001)) * bounce;
                shaded += half3(.006,.006,.014) * (1 - noon);
                return half4(shaded, ink.a);
            }
            ENDHLSL
        }
    }
}
