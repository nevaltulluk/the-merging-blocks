Shader "Jelly Jumble/Glossy Jelly"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Gloss ("Clearcoat Highlight", Range(0, 1)) = 0.55
        _SoftReflection ("Soft Reflection", Range(0, 0.4)) = 0.05
        _Depth ("Rounded Depth", Range(0, 0.6)) = 0.24
        _BevelWidth ("Bevel Width (world units)", Range(0.01, 0.3)) = 0.12
        _CornerRadius ("Corner Radius (world units)", Range(0.01, 0.3)) = 0.15
        [HideInInspector] _PieceSize ("Piece Size", Vector) = (1,1,0,0)
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        // Local position drives the lighting, so dynamic mesh batching must not bake it to world space.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Name "JellyGloss"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex JellyVertex
            #pragma fragment JellyFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 faceUV : TEXCOORD1;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _PieceSize;
                half _Gloss;
                half _SoftReflection;
                half _Depth;
                float _BevelWidth;
                float _CornerRadius;
            CBUFFER_END

            Varyings JellyVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                // Unlike texture UVs, these remain uniform across a nine-sliced rectangle.
                o.faceUV = input.positionOS.xy / max(_PieceSize.xy, float2(0.001, 0.001)) + 0.5;
                return o;
            }

            half4 JellyFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 body = CommonUnlitFragment(input, input.color);
                float2 uv = saturate(input.faceUV);
                float2 halfSize = max(_PieceSize.xy * 0.5, float2(0.001, 0.001));
                float radius = min(_CornerRadius, min(halfSize.x, halfSize.y) * 0.8);
                float2 p = (uv - 0.5) * _PieceSize.xy;
                float2 q = abs(p) - (halfSize - radius);
                float2 outside = max(q, 0.0);
                float distanceToEdge = length(outside) + min(max(q.x, q.y), 0.0) - radius;
                float2 edgeDirection = length(outside) > 0.0001
                    ? normalize(outside) : (q.x > q.y ? float2(1,0) : float2(0,1));
                edgeDirection *= sign(p);
                float bevel = 1.0 - smoothstep(0.0, _BevelWidth, -distanceToEdge);
                float2 slope = edgeDirection * bevel * 0.8 + (uv - 0.5) * 0.18;
                float3 normal = normalize(float3(slope, sqrt(saturate(1.0 - dot(slope, slope)))));
                float3 light = normalize(float3(-0.4, 0.65, 1.0));
                float diffuse = saturate(dot(normal, light));
                float lighting = lerp(1.0, diffuse / light.z, _Depth);
                // Keep the broad face close to its palette brightness; depth comes from the bevel.
                lighting *= lerp(0.96, 1.06, smoothstep(0.0, 1.0, uv.y));
                half3 color = body.rgb * lighting;

                // A broad softbox reflection and a narrower clearcoat glint give a polished candy surface.
                float2 softDelta = (uv - float2(0.34, 0.78)) / float2(0.7, 0.36);
                float softReflection = exp2(-dot(softDelta, softDelta) * 3.0) * _SoftReflection;
                float2 glintDelta = (uv - float2(0.3, 0.86)) / float2(0.22, 0.032);
                float glint = exp2(-dot(glintDelta, glintDelta) * 3.0) * _Gloss;
                float3 halfway = normalize(light + float3(0, 0, 1));
                float rimGlint = pow(saturate(dot(normal, halfway)), 48.0) * bevel * _Gloss * 0.35;
                // The broad reflection lifts the existing color instead of washing it toward white.
                color *= 1.0 + softReflection;
                color = lerp(color, half3(1,1,1), saturate(glint + rimGlint));
                // Gloss never changes opacity: solid centers, antialiased edges, and ghost fades are preserved.
                return half4(color, body.a);
            }
            ENDHLSL
        }
    }
}
