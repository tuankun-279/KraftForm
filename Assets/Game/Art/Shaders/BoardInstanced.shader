// Every board element is one instanced quad: cells, folded paper pieces, silhouette outlines, glyphs, hint outlines and
// soft shadows. Per instance: colour, second colour, shape (kind, radius, size in px) and a clip rectangle in world px.
// Instances inside one draw call are blended in order, so the board draws in the reference's painter order.
Shader "KraftForm/BoardInstanced"
{
    Properties
    {
        _Crease ("Crease", Color) = (1, 1, 1, 0.55)
        _FiberB ("Fiber B", Color) = (1, 0.94, 0.84, 0.12)
        [NoScaleOffset] _GrainKraft ("Kraft grain (generated art, 0.5 = no change)", 2D) = "grey" {}
        [NoScaleOffset] _GrainBoard ("Board grain (generated art, 0.5 = no change)", 2D) = "grey" {}
        _GrainAmount ("Board grain amount", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "BoardInstanced"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Crease;
                float4 _FiberB;
                float _GrainAmount;
            CBUFFER_END
            TEXTURE2D(_GrainKraft); SAMPLER(sampler_GrainKraft);
            TEXTURE2D(_GrainBoard); SAMPLER(sampler_GrainBoard);

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Shape)   // x kind, y radius px, zw quad size px
                UNITY_DEFINE_INSTANCED_PROP(float4, _Clip)    // world px: xmin, ymin, xmax, ymax
            UNITY_INSTANCING_BUFFER_END(Props)

            // Keep in step with BoardBatch.Kind.
            #define K_RECT 0
            #define K_FOLD 1
            #define K_FOLD_FLIP 2
            #define K_DIAMOND 3
            #define K_CIRCLE 4
            #define K_TRIANGLE 5
            #define K_ROUND_OUTLINE 6
            #define K_ROUND_FILL 7
            #define K_DASH_H 8
            #define K_DASH_V 9
            #define K_SOFT 10
            #define K_CORNER 11
            #define K_FIBERS 12   // the kraft background: theme colour times the generated kraft grain

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float2 origin : TEXCOORD2;   // world px of the quad's corner: board grain moves and zooms with its quad
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.uv = float2(v.uv.x, 1.0 - v.uv.y);   // top-left origin, like the canvas
                o.world = w.xy;
                o.origin = TransformObjectToWorld(float3(0, 0, 0)).xy;
                return o;
            }

            // Signed distance (px) to a rounded rectangle filling the quad.
            float RoundRect(float2 p, float2 size, float r)
            {
                float2 q = abs(p - size * 0.5) - (size * 0.5 - r);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            // Generated board-paper grain over a quad: 1 at the grain's median, 256 px tiles offset per quad so
            // neighbouring cells do not repeat each other.
            float BoardGrain(Varyings i, float2 p)
            {
                float2 uv = p / 384.0 + frac(i.origin * 0.00731);
                float g = SAMPLE_TEXTURE2D(_GrainBoard, sampler_GrainBoard, uv).r * 2.0;
                return lerp(1.0, g, _GrainAmount);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 clipR = UNITY_ACCESS_INSTANCED_PROP(Props, _Clip);
                if (i.world.x < clipR.x || i.world.y < clipR.y || i.world.x > clipR.z || i.world.y > clipR.w) discard;

                float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float4 c2 = UNITY_ACCESS_INSTANCED_PROP(Props, _Color2);
                float4 sh = UNITY_ACCESS_INSTANCED_PROP(Props, _Shape);
                int kind = (int)round(sh.x);
                float2 uv = i.uv;
                float2 size = max(sh.zw, 0.001);
                float2 p = uv * size;
                float a = 1.0;

                if (kind == K_FOLD || kind == K_FOLD_FLIP)
                {
                    bool flip = kind == K_FOLD_FLIP;
                    bool light = flip ? (uv.y > uv.x) : (uv.x + uv.y < 1.0);
                    float4 col = light ? float4(c2.rgb, c.a) : c;
                    float d = flip ? abs(p.x - p.y) * 0.70710678 : abs(p.x + p.y - size.x) * 0.70710678;
                    float crease = saturate(1.0 - d);
                    col.rgb = lerp(col.rgb, _Crease.rgb, _Crease.a * crease);
                    col.rgb *= BoardGrain(i, p);
                    return half4(col);
                }
                if (kind == K_FIBERS)
                {
                    // the body background: the kraft colour times the generated, seamless kraft paper (one tile = 256 CSS px)
                    float2 css = p / max(sh.y, 0.001);
                    float g = SAMPLE_TEXTURE2D(_GrainKraft, sampler_GrainKraft, css / 256.0).r * 2.0;
                    return half4(c.rgb * g, 1);
                }
                if (kind == K_DIAMOND) a = saturate((0.5 - (abs(uv.x - 0.5) + abs(uv.y - 0.5))) * size.x + 0.5);
                else if (kind == K_CIRCLE) a = saturate((0.5 - length(uv - 0.5)) * size.x + 0.5);
                else if (kind == K_TRIANGLE) a = (abs(uv.x - 0.5) * 2.0 <= uv.y) ? 1.0 : 0.0;
                else if (kind == K_ROUND_FILL) a = saturate(0.5 - RoundRect(p, size, sh.y));
                else if (kind == K_ROUND_OUTLINE) a = saturate(c2.x * 0.5 + 0.5 - abs(RoundRect(p, size, sh.y)));
                else if (kind == K_DASH_H) a = fmod(p.x, c2.x + c2.y) < c2.x ? 1.0 : 0.0;
                else if (kind == K_DASH_V) a = fmod(p.y, c2.x + c2.y) < c2.x ? 1.0 : 0.0;
                else if (kind == K_SOFT) a = saturate(-RoundRect(p, size, sh.y) / max(sh.y, 0.001));   // quad = rect grown by the blur (sh.y)
                else if (kind == K_CORNER) a = uv.x >= uv.y ? 1.0 : 0.0;
                float3 rgb = kind == K_SOFT ? c.rgb : c.rgb * BoardGrain(i, p);
                return half4(rgb, c.a * a);
            }
            ENDHLSL
        }
    }
}
