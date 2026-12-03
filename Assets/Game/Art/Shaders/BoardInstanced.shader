// Every board element is one instanced quad: cells, folded paper pieces, silhouette outlines, glyphs, hint outlines and
// soft shadows. Every shape comes from the generated shape kit (Art/Board/shape_kit.png, cut by
// ArtRef/tools/cut_batch2.py from a Codex image): rounded and soft shapes are 9-sliced from their cell, dashes repeat
// the bar cell, folded tiles blend the two colours by the cell's shade. Per instance: colour, second colour, shape (kind, radius, size in px) and a clip rectangle in world px.
// Instances inside one draw call are blended in order, so the board draws in the reference's painter order.
Shader "KraftForm/BoardInstanced"
{
    Properties
    {
        _Crease ("Crease", Color) = (1, 1, 1, 0.55)
        _FiberB ("Fiber B", Color) = (1, 0.94, 0.84, 0.12)
        [NoScaleOffset] _GrainKraft ("Kraft grain (generated art, 0.5 = no change)", 2D) = "grey" {}
        [NoScaleOffset] _GrainBoard ("Board grain (generated art, 0.5 = no change)", 2D) = "grey" {}
        [NoScaleOffset] _ShapeKit ("Shape kit (generated art, 4 x 4 cells: rgb shade, a coverage)", 2D) = "white" {}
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
            TEXTURE2D(_ShapeKit); SAMPLER(sampler_ShapeKit);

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

            // Shape kit cells (keep in step with KIT in ArtRef/tools/cut_batch2.py): each object fills its 256 px cell
            // inside a 16 px margin. Fractions measured by the cutter: corner of the rounded squares, fade of the glow.
            #define C_PAPER 0
            #define C_ROUND 4
            #define C_BAR 6
            #define C_DIAMOND 7
            #define C_CIRCLE 8
            #define C_TRIANGLE 9
            #define C_CORNER 10
            #define C_SOFT 11
            #define C_FOLD_TILE 12
            #define F_ROUND 0.127
            #define F_SOFT 0.186

            // The kit texel for a cell and a position u (0..1, top-left origin) on its object; mip from the drawn size.
            float4 Kit(int cell, float2 u, float sizePx)
            {
                float2 cxy = float2(cell % 4, cell / 4);
                float2 inCell = (16.0 + saturate(u) * 224.0) / 256.0;
                float2 auv = float2((cxy.x + inCell.x) * 0.25, 1.0 - (cxy.y + inCell.y) * 0.25);
                float lod = max(0.0, log2(224.0 / max(sizePx, 1.0)));
                return SAMPLE_TEXTURE2D_LOD(_ShapeKit, sampler_ShapeKit, auv, lod);
            }

            // 9-slice along one axis: p px in a quad of size px, border b px shows the first / last f of the object.
            float Slice(float p, float size, float b, float f)
            {
                b = min(b, size * 0.5);
                if (p < b) return p / max(b, 1e-3) * f;
                if (p > size - b) return 1.0 - (size - p) / max(b, 1e-3) * f;
                return f + (p - b) / max(size - 2.0 * b, 1e-3) * (1.0 - 2.0 * f);
            }

            float2 Slice2(float2 p, float2 size, float b, float f) { return float2(Slice(p.x, size.x, b, f), Slice(p.y, size.y, b, f)); }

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

                float big = max(size.x, size.y);
                if (kind == K_FOLD || kind == K_FOLD_FLIP)
                {
                    // the folded paper tile: light half (second colour) upper left, mirrored top to bottom when flipped
                    float2 u = kind == K_FOLD_FLIP ? float2(uv.x, 1.0 - uv.y) : uv;
                    float4 k = Kit(C_FOLD_TILE, u, big);
                    float4 col = lerp(c, float4(c2.rgb, c.a), k.r);
                    return half4(col.rgb, c.a * k.a);
                }
                if (kind == K_FIBERS)
                {
                    // the body background: the kraft colour times the generated, seamless kraft paper (one tile = 256 CSS px)
                    float2 css = p / max(sh.y, 0.001);
                    float g = SAMPLE_TEXTURE2D(_GrainKraft, sampler_GrainKraft, css / 256.0).r * 2.0;
                    return half4(c.rgb * g, 1);
                }
                float4 k = float4(1, 1, 1, 1);
                if (kind == K_RECT) k = Kit(C_PAPER, Slice2(p, size, 3.0, 0.02), big);
                else if (kind == K_DIAMOND) k = Kit(C_DIAMOND, uv, big);
                else if (kind == K_CIRCLE) k = Kit(C_CIRCLE, uv, big);
                else if (kind == K_TRIANGLE) k = Kit(C_TRIANGLE, uv, big);
                else if (kind == K_CORNER) k = Kit(C_CORNER, uv, big);
                else if (kind == K_ROUND_FILL) k = Kit(C_ROUND, Slice2(p, size, sh.y, F_ROUND), sh.y / F_ROUND);
                else if (kind == K_ROUND_OUTLINE)
                {
                    // the rounded paper square minus itself inset by the line width (c2.x px), so any width keeps its corner
                    float lw = max(c2.x, 0.5);
                    k = Kit(C_ROUND, Slice2(p, size, sh.y, F_ROUND), sh.y / F_ROUND);
                    float2 pi = p - lw, si = size - 2.0 * lw;
                    float inner = 0.0;
                    if (all(pi >= 0.0) && all(pi <= si) && all(si > 0.0))
                        inner = Kit(C_ROUND, Slice2(pi, si, max(sh.y - lw, 0.5), F_ROUND), sh.y / F_ROUND).a;
                    k.a = saturate(k.a - inner);
                }
                else if (kind == K_SOFT) k = Kit(C_SOFT, Slice2(p, size, sh.y, F_SOFT), sh.y / F_SOFT);
                else if (kind == K_DASH_H || kind == K_DASH_V)
                {
                    // dashes repeat the bar: c2.x dash length, c2.y gap (px)
                    float along = kind == K_DASH_H ? p.x : p.y;
                    float across = kind == K_DASH_H ? uv.y : uv.x;
                    float lp = fmod(along, c2.x + c2.y);
                    k = lp < c2.x ? Kit(C_BAR, float2(lp / max(c2.x, 1e-3), across), c2.x) : float4(0, 0, 0, 0);
                }
                float3 rgb = kind == K_SOFT ? c.rgb : c.rgb * k.rgb * BoardGrain(i, p);
                return half4(rgb, c.a * k.a);
            }
            ENDHLSL
        }
    }
}
