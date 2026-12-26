#include "sh_Utils.h"

// The logo of the intro, like sh_LogoAnimation.fs of osu-resources. That one draws nothing in a framebuffer, and the whole game is
// in one when its gamma is changed.

layout(location = 0) in lowp vec4 v_Colour;
layout(location = 1) in mediump vec2 v_TexCoord;

layout(set = 0, binding = 0) uniform lowp texture2D m_Texture;
layout(set = 0, binding = 1) uniform lowp sampler m_Sampler;

layout(std140, set = 1, binding = 0) uniform m_AnimationData
{
    lowp float progress;
};

layout(location = 0) out vec4 o_Colour;

void main(void)
{
    // the global uniforms have to be used (https://github.com/ppy/osu-framework/issues/5719), this is always 1.
    float one = min(g_BackbufferDraw ? 1.0 : 2.0, 1.0);

    vec4 texel = texture(sampler2D(m_Texture, m_Sampler), v_TexCoord, -0.9) * one;

    // progress information is stored in the red channel,
    // and alpha information is stored in the green channel.
    float current = texel.r;
    float alpha = texel.g;

    o_Colour = current < progress ? vec4(v_Colour.rgb, v_Colour.a * alpha) : vec4(0);
}
