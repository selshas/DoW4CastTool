// The minimap canvas's background in the mod: the map's image on black, the playable area's border over it, and its outside darkened.
Shader "Canvas/shd_minimap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map Image", 2D) = "black" {}
        _BorderColor ("Border Color", Color) = (1,1,1,1)
        _BorderWidth ("Border Width (for an image of 1024 pixels)", Float) = 3
        _OutsideBrightness ("Outside Brightness", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            #define AREA_SIZE 1024.0 // Same as the mod's PlayableAreaTexture.
            #define DISTANCE_STEP 16.0

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _BorderColor;
            float _BorderWidth;
            float _OutsideBrightness;

            // The distance to the playable area's edge (see the mod's PlayableAreaTexture). Only with _HasArea.
            sampler2D _AreaTex;
            float _HasArea;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 image = tex2D(_MainTex, i.uv);
                float3 color = image.rgb * image.a * i.color.rgb;

                // In the area texture's pixels.
                float edgeDistance = ((tex2D(_AreaTex, i.uv).r * 255.0) - 128.0) / DISTANCE_STEP; // Below 0: outside.
                float screenPixel = max(length(ddx(i.uv)) * AREA_SIZE, 1e-3);

                // Their sides are smoothed over a screen pixel.
                float outside = saturate(0.5 - (edgeDistance / screenPixel)) * _HasArea;
                float border = saturate((((_BorderWidth * 0.5) - abs(edgeDistance)) / screenPixel) + 0.5) * _HasArea;

                color *= lerp(1.0, _OutsideBrightness, outside);
                color = lerp(color, _BorderColor.rgb, border * _BorderColor.a);

                return float4(color, i.color.a);
            }
            ENDCG
        }
    }
}
