// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Rulesets.UI
{
    /// <summary>
    /// Decides what the keys of the player do. Without a call to <see cref="RulesetInputManager{T}.PressTranslated"/> a press does nothing at all:
    /// only the translated presses reach the objects, the key counter and the replay.
    /// </summary>
    public interface IInputTranslator<in T>
        where T : struct
    {
        /// <summary>The player pressed a key. With more than one key bound to an action, this comes for each of them.</summary>
        void OnKeyPressed(T key);

        void OnKeyReleased(T key);
    }
}
