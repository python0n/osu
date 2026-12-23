#ifndef TSG_GAMMA_FS
#define TSG_GAMMA_FS

layout(location = 2) in mediump vec2 v_TexCoord;

layout(std140, set = 0, binding = 0) uniform m_TsgGammaParameters
{
	mediump float g_InverseGamma;
};

layout(set = 1, binding = 0) uniform lowp texture2D m_Texture;
layout(set = 1, binding = 1) uniform lowp sampler m_Sampler;

layout(location = 0) out vec4 o_Colour;

void main(void)
{
	vec3 colour = texture(sampler2D(m_Texture, m_Sampler), v_TexCoord).rgb;
	o_Colour = vec4(pow(clamp(colour, 0.0, 1.0), vec3(g_InverseGamma)), 1.0);
}

#endif
