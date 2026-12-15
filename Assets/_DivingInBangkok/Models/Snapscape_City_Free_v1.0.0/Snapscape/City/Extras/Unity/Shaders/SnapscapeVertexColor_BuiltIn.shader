// Low-poly vertex color shader for the Built-in Render Pipeline.
// Colors come from mesh vertex colors (exported from Blender as sRGB) - no textures needed.
Shader "Snapscape/VertexColorLit BuiltIn"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        CGPROGRAM
        #pragma surface surf Lambert vertex:vert fullforwardshadows
        #pragma target 3.0

        fixed4 _Tint;

        struct Input
        {
            float4 vcol;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.vcol = v.color;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 c = IN.vcol.rgb;
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c = GammaToLinearSpace(c);   // vertex colors are stored as sRGB
            #endif
            o.Albedo = c * _Tint.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
