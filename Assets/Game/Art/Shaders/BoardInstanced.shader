// Every board element is one instanced quad: cells, folded paper pieces, silhouette outlines, glyphs, hint outlines and
// soft shadows. Per instance: colour, second colour, shape (kind, radius, size in px) and a clip rectangle in world px.
// Instances inside one draw call are blended in order, so the board draws in the reference's painter order.
Shader "KraftForm/BoardInstanced"
{
    Properties
    {
        _Crease ("Crease", Color) = (1, 1, 1, 0.55)
        _FiberB ("Fiber B", Color) = (1, 0.94, 0.84, 0.12)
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
            CBUFFER_END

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
            #define K_FIBERS 12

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
                return o;
            }

            // Signed distance (px) to a rounded rectangle filling the quad.
            float RoundRect(float2 p, float2 size, float r)
            {
                float2 q = abs(p - size * 0.5) - (size * 0.5 - r);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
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
                    return half4(col);
                }
                if (kind == K_FIBERS)
                {
                    // body background of the reference: two repeating 1 px fibre lines (100deg every 7 px, 10deg every 11 px) over the kraft colour
                    float2 css = p / max(sh.y, 0.001);
                    float ta = dot(css, float2(0.98481, 0.17365)), tb = dot(css, float2(0.17365, -0.98481));
                    float ma = frac(ta / 7.0) * 7.0 < 1.0 ? 1.0 : 0.0, mb = frac(tb / 11.0) * 11.0 < 1.0 ? 1.0 : 0.0;
                    float3 col = c.rgb;
                    col = lerp(col, _FiberB.rgb, _FiberB.a * mb);
                    col = lerp(col, c2.rgb, c2.a * ma);
                    return half4(col, 1);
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
                return half4(c.rgb, c.a * a);
            }
            ENDHLSL
        }
    }
}
