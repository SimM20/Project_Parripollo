// Aviso de ceniza: contorno pixel-perfect que late y un brillo interior sobre un sprite de carbon.
// Lo dibuja el hijo "AshAlert" del prefab Coal (ver AshAlert.cs) con el mismo sprite que el carbon.
//
// El quad se agranda _OutlineWidth texels hacia cada lado para que el contorno entre afuera del
// sprite (los sprites de carbon no tienen margen transparente). Supone sprite FullRect que ocupa
// toda su textura, como los de Art/Sprites/Coal. Funciona con y sin batching: el corrimiento se
// hace segun la esquina del quad (UV), no segun el centro del objeto.
//
// Sin iluminacion a proposito: la ceniza tiene que verse aunque la parrilla este a oscuras.
// El alfa del color del renderer es la intensidad general (AshAlert lo maneja: fundido, capa oculta).
Shader "Parripollo/Sprites/Ash Alert"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}

        [Header(Contorno)]
        _OutlineColor ("Outline Color", Color) = (0.93, 0.95, 1, 1)
        [IntRange] _OutlineWidth ("Outline Width (texels)", Range(1, 3)) = 1
        _PixelWorldSize ("Texel Size (world units)", Float) = 0.04

        [Header(Brillo interior)]
        _InnerColor ("Inner Color", Color) = (1, 1, 1, 1)
        _InnerStrength ("Inner Strength", Range(0, 1)) = 0.22

        [Header(Latido)]
        _PulseSpeed ("Pulses per second", Range(0, 6)) = 1.4
        _PulseMin ("Pulse Min", Range(0, 1)) = 0.25

        [Header(Destello al apagarse)]
        _Flash ("Flash (0..1, lo maneja AshAlert)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "AshAlert"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _PixelWorldSize;
                half4 _InnerColor;
                half _InnerStrength;
                float _PulseSpeed;
                half _PulseMin;
                half _Flash;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;

                // Cada esquina se corre hacia afuera: el quad crece _OutlineWidth texels por lado.
                float2 corner = sign(v.uv - 0.5);
                float3 pos = v.positionOS;
                pos.xy += corner * _OutlineWidth * _PixelWorldSize;

                o.positionCS = TransformObjectToHClip(pos);
                o.uv = v.uv + corner * _OutlineWidth * _MainTex_TexelSize.xy;
                o.color = v.color;
                return o;
            }

            half SampleAlpha(float2 uv)
            {
                // Afuera de la textura no hay sprite (el clamp repetiria el borde).
                if (any(uv < 0.0) || any(uv > 1.0)) return 0;
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy * _OutlineWidth;

                half center = SampleAlpha(i.uv);

                half around = 0;
                around = max(around, SampleAlpha(i.uv + float2( t.x, 0)));
                around = max(around, SampleAlpha(i.uv + float2(-t.x, 0)));
                around = max(around, SampleAlpha(i.uv + float2(0,  t.y)));
                around = max(around, SampleAlpha(i.uv + float2(0, -t.y)));
                around = max(around, SampleAlpha(i.uv + float2( t.x,  t.y)));
                around = max(around, SampleAlpha(i.uv + float2(-t.x,  t.y)));
                around = max(around, SampleAlpha(i.uv + float2( t.x, -t.y)));
                around = max(around, SampleAlpha(i.uv + float2(-t.x, -t.y)));

                half inside = step(0.5, center);
                half outline = step(0.5, around) * (1 - inside);

                // Todas las cenizas laten juntas: se leen como un solo aviso.
                half wave = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed * 6.2831853);
                half pulse = lerp(_PulseMin, 1, wave);

                // El destello del apagado manda por encima del latido.
                half outlineA = outline * _OutlineColor.a * max(pulse, _Flash);
                half innerA = inside * max(_InnerStrength * pulse, _Flash * 0.85);

                half3 rgb = outline > 0 ? _OutlineColor.rgb : _InnerColor.rgb;
                half a = (outlineA + innerA) * i.color.a;

                return half4(rgb * i.color.rgb, a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
