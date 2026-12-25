Shader "Jelly Jumble/Glossy Jelly"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Gloss ("Highlight", Range(0, 1)) = 0.6
        _SoftReflection ("Soft Skylight", Range(0, 0.4)) = 0.1
        _Depth ("Lip Darkness", Range(0, 0.6)) = 0.34
        _BevelWidth ("Light Edge Width (fraction of a cell)", Range(0.005, 0.1)) = 0.022
        _LipHeight ("Lower Lip (fraction of a cell)", Range(0, 0.2)) = 0.075
        _CornerRadius ("Corner Radius (fraction of a cell)", Range(0.01, 0.3)) = 0.05
        [HideInInspector] _Kitten ("Gaze XY, openness, inverse cell size", Vector) = (0,0,0,0)
        [HideInInspector] _PieceSize ("Piece Size", Vector) = (0,0,0,0)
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
                float4 face : TEXCOORD1; // xy = coordinates, zw = aspect in short-side units
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _PieceSize;
                float4 _Kitten;
                half _Gloss;
                half _SoftReflection;
                half _Depth;
                float _BevelWidth;
                float _LipHeight;
                float _CornerRadius;
            CBUFFER_END

            Varyings JellyVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                // Goal icons are simple square UI quads without per-piece sizing.
                if (_PieceSize.x == 0)
                {
                    Varyings icon = CommonUnlitVertex(input);
                    icon.color = input.color * _Color;
                    icon.face = float4(input.uv, 1, 1);
                    return icon;
                }

                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                // Local coordinates stay uniform across nine-slice borders.
                float2 size = max(_PieceSize.xy, 0.001);
                o.face.xy = input.positionOS.xy / size + 0.5;
                o.face.zw = size / min(size.x, size.y);
                return o;
            }

            // Positive inside, zero on the outline.
            float Inside(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - halfSize + radius;
                return radius - length(max(q, 0)) - min(max(q.x, q.y), 0);
            }

            #include "KittenFace.hlsl"

            half4 JellyFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Work in units of the short side, then convert to cells: a half or quarter piece is
                // half a cell across. Every piece gets the same corner and lip, whatever its size.
                float2 size = input.face.zw;
                float2 uv = input.face.xy;
                float2 offset = clamp(_PieceSize.zw, -1.0, 1.0);
                float cell = 1.0 + max(abs(offset.x), abs(offset.y));
                float2 halfSize = size * 0.5 / cell;
                float2 p = (uv - 0.5) * size / cell;

                // A block with a flat face, seen from slightly above: the lip is what
                // the face leaves uncovered along the bottom.
                float lip = _LipHeight * (halfSize.y < 0.375 ? 0.75 : 1.0);
                float body = Inside(p, halfSize, _CornerRadius);
                float2 up = float2(0, lip * 0.5);
                float face = Inside(p - up, halfSize - up, _CornerRadius);
                float aa = max(fwidth(p.y), 0.0005);
                half alpha = smoothstep(0.0, aa * 1.5, body) * input.color.a;
                half onFace = smoothstep(0.0, aa * 1.5, face);

                half3 dye = input.color.rgb;
                half3 side = dye * (0.55 + 0.45 * dye) * (1.0 - _Depth);
                half3 top = dye * (0.93 + 0.09 * uv.y);
                // Light passing through the jelly gathers softly near the foot of the face.
                float2 pool = (uv - float2(0.58, 0.2)) / float2(0.55, 0.3);
                top += sqrt(dye) * 0.10 * exp2(-dot(pool, pool) * 1.6);
                half sky = smoothstep(0.35, 1.0, uv.y) * _SoftReflection;

                // Crisp light edge along the top, fainter on the left; the right edge falls away.
                float2 fromTopLeft = float2(p.x + halfSize.x, halfSize.y - p.y);
                half nearEdge = 1.0 - smoothstep(_BevelWidth * 0.6, _BevelWidth, face);
                half lit = 1.0 - smoothstep(_BevelWidth, _CornerRadius, fromTopLeft.y);
                half left = 1.0 - smoothstep(_BevelWidth, _CornerRadius, fromTopLeft.x);
                half right = 1.0 - smoothstep(_BevelWidth, _CornerRadius, halfSize.x - p.x);
                top *= 1.0 - 0.12 * nearEdge * right * (1.0 - lit);
                half white = nearEdge * max(lit, left * 0.45) * _Gloss * 0.7 + sky;

                // One small wet glint per jelly, on its upper left piece.
                float2 glint = fromTopLeft - float2(0.125, 0.085);
                glint.x -= clamp(glint.x, -0.035, 0.035);
                half facing = 1.0 - max(saturate(offset.x), saturate(-offset.y));
                white += (1.0 - smoothstep(0.012, 0.021, length(glint))) * _Gloss * facing;
                top = lerp(top, half3(1, 1, 1), saturate(white));
                if (_Kitten.w > 0)
                    top = KittenFace(top, uv, _PieceSize.xy * _Kitten.w, _Kitten.xyz);
                return half4(lerp(side, top, onFace), alpha);
            }
            ENDHLSL
        }
    }
}
