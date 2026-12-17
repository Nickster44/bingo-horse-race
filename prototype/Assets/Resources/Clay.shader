Shader "Race/Clay" {
 Properties { _Color ("Tint", Color) = (1,1,1,1) }
 SubShader {
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   fixed4 _Color;
   struct Vertex { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; };
   Vertex vert(appdata_base v) {
    Vertex o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.normal = UnityObjectToWorldNormal(v.normal);
    return o;
   }
   fixed4 frag(Vertex i) : SV_Target {
    float sun = saturate(dot(normalize(i.normal),normalize(float3(-.5,1,-.4))));
    return fixed4(_Color.rgb*(.53+.56*sun),1);
   }
   ENDCG
  }
 }
}
