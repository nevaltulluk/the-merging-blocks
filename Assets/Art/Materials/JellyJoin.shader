Shader "Jelly Jumble/Surface Tension"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Phase ("Contact", Float) = 0
        [HideInInspector] _BoxCount ("Local pieces", Float) = 0
        [HideInInspector] _LobeA ("First piece", Vector) = (0,0,0,0)
        [HideInInspector] _LobeB ("Second piece", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; float2 localPos : TEXCOORD1; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _LobeA, _LobeB;
                float _Phase;
                float _BoxCount;
                float4 _Boxes[9];
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                Varyings o = CommonUnlitVertex(v);
                o.localPos = v.positionOS.xy;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            // Match JellyGloss at rest, so nothing jumps when this surface takes over.
            static const float Corner = 0.05;
            static const float Lip = 0.075;

            float box(float2 p, float2 center, float2 size, float radius)
            {
                float2 q = abs(p - center) - size + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            float lobe(float2 p, float4 rect, float gather, float pinch)
            {
                float2 center = rect.xy * (1.0 - 0.20 * gather) * (1.0 - 0.90 * pinch);
                float2 size = lerp(rect.zw, float2(0.17, 0.17), pinch);
                float shortSide = min(size.x, size.y);
                float radius = lerp(Corner, shortSide * lerp(0.26, 1.0, pinch), gather);
                return box(p, center, size, radius);
            }

            float joinEdge(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1 - h);
            }

            float group(float2 p, float gather)
            {
                // Neighbour tiles sample the same rectangles in the same order.
                // The interior rim dissolves while the outer silhouette softens.
                float k = lerp(0.005, 0.13, gather);
                float d = 2.0;
                [loop] for (int j = 0; j < (int)_BoxCount; j++)
                {
                    float4 rect = _Boxes[j];
                    float2 size = rect.zw + 0.014 * gather;
                    float radius = lerp(Corner, min(size.x, size.y) * 0.26, gather);
                    d = joinEdge(d, box(p, rect.xy, size, radius), k);
                }
                return d;
            }

            float pair(float2 p, float gather, float pinch)
            {
                // Smooth union removes the internal rim as the two skins meet.
                return joinEdge(lobe(p, _LobeA, gather, pinch), lobe(p, _LobeB, gather, pinch),
                    lerp(0.005, 0.13, gather));
            }

            // At launch, thin the trailing end. Keep the glint at the top left
            // even though each quad points along a different spray direction.
            half4 droplet(float2 p, half4 dye)
            {
                float2 q = p / 0.445;
                // The bead stays round until it breaks. Flying drops keep soft, flat sides.
                float tension = saturate(-_Phase - 2.0);
                q.y *= 1.0 + tension * (0.17 - 0.36 * q.x);
                float corner = _Phase <= -2.0 ? 0.58 + 0.16 * tension : 1.0;
                float radius = 1.0 + box(q, 0, 1.0, corner);
                float aa = max(0.001, fwidth(radius));
                half alpha = 1.0 - smoothstep(1.0 - 0.5 * aa, 1.0 + 0.5 * aa, radius);
                float2 axis = TransformObjectToWorldDir(float3(1, 0, 0)).xy;
                float2 uv = axis * q.x + float2(-axis.y, axis.x) * q.y;
                half3 col = dye.rgb * (1.04 + 0.20 * uv.y - 0.32 * smoothstep(0.64, 1.0, radius));
                half light = smoothstep(0.48, 0.84, -uv.y) * (1.0 - smoothstep(0.84, 1.0, radius));
                col += sqrt(dye.rgb) * light * 0.58;
                float glint = length(uv - float2(-0.35, 0.42));
                col = lerp(col, half3(1,1,1), 0.86 * (1.0 - smoothstep(0.12, 0.31 + 0.3 * aa, glint)));
                return half4(col, dye.a * alpha);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.localPos;
                float d;
                float lower; // the same outline, sampled a lip's height below
                float bevel;
                float glow;
                if (_Phase < 0) return droplet(p, i.color);
                if (_BoxCount > 0)
                {
                    glow = smoothstep(0.0, 0.48, _Phase);
                    d = group(p, glow);
                    lower = group(p - float2(0, Lip), glow);
                    bevel = lerp(0.03, 0.115, glow);
                }
                else
                {
                    p *= 2.24;
                    glow = smoothstep(0.0, 0.51, _Phase);
                    float pinch = smoothstep(0.72, 1.0, _Phase);
                    d = pair(p, glow, pinch);
                    lower = pair(p - float2(0, Lip), glow, pinch);
                    bevel = lerp(0.03, 0.15, glow);
                }
                float aa = max(fwidth(d), 0.001);
                float alpha = 1.0 - smoothstep(-aa * 0.6, aa * 0.6, d);
                float2 grad = float2(ddx(d), ddy(d)) / max(float2(abs(ddx(p.x)),abs(ddy(p.y))),0.00001);
                grad.y *= sign(ddy(p.y));
                float edge = 1.0 - smoothstep(0, bevel, -d);
                float3 n = normalize(float3(grad * (edge * 1.8), 1));
                float shine = saturate(dot(n, normalize(float3(-0.37, 0.58, 1.0))));
                float rim = saturate(dot(n.xy, float2(-0.45, 0.88)));
                // Keep the transmitted light on the moving lower contour as
                // the individual pieces give way to a single surface.
                half under = saturate(dot(n.xy, float2(0.34, -0.94)));
                half band = under * (1.0 - smoothstep(0.0, 0.51, abs(edge - 0.38)));
                half3 rgb = i.color.rgb * (0.91 + 0.21 * glow - 0.54 * edge + 0.54 * rim);
                rgb += sqrt(i.color.rgb) * (0.67 * band);
                float spec = pow(shine, 44.0) * (0.54 + 0.40 * glow);
                rgb = lerp(rgb, half3(1,1,1), saturate(spec + 0.16 * rim * glow));
                // Starts as the flat block it replaces and turns wet as it gathers.
                half3 dye = i.color.rgb;
                half onFace = 1.0 - smoothstep(-aa * 0.6, aa * 0.6, lower);
                half3 flatRgb = lerp(dye * (0.55 + 0.45 * dye) * 0.66, lerp(dye, half3(1,1,1), 0.06), onFace);
                rgb = lerp(flatRgb, rgb, glow);
                return half4(rgb, alpha * i.color.a);
            }
            ENDHLSL
        }
    }
}
