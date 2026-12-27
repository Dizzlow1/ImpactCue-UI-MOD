using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                var frame = Time.frameCount;
                if (_lastInterfacePreferenceFrame != frame)
                {
                    ApplyInterfaceTextPreferences(false);
                    _lastInterfacePreferenceFrame = frame;
                }
                return;
            }

            _texButton = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.SurfaceTexture, SettingsUiTheme.Colors.BorderSubtle, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texButtonHover = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.SurfaceHoverTexture, SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texButtonActive = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.SurfaceActiveTexture, SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texSelected = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.SelectedSurface, SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texSelectedHover = MakeOutlinedRoundedTex(Color.Lerp(SettingsUiTheme.Colors.SelectedSurface, GetInterfaceAccentColor(), .12f), SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texAccent = MakeRoundedTex(GetInterfaceAccentColor(1f), (int)SettingsUiTheme.Metrics.RadiusControl);
            _texReset = MakeRoundedTex(new Color(0.34f, 0.14f, 0.14f, 0.95f), (int)SettingsUiTheme.Metrics.RadiusControl);
            _texTextField = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.TextFieldSurface, SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texTransparent = MakeTex(new Color(0f, 0f, 0f, 0f));
            _texCategoryHover = MakeRoundedTex(SettingsUiTheme.Colors.HoverSurface, 6);
            _texRowHover = MakeTex(new Color(0.75f, 0.82f, 0.91f, 0.032f));
            _texCardSurface = MakeRoundedTex(SettingsUiTheme.Colors.CardSurface, (int)SettingsUiTheme.Metrics.RadiusCard);
            _texControlSurface = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.ControlSurface, SettingsUiTheme.Colors.BorderSubtle, (int)SettingsUiTheme.Metrics.RadiusControl);
            _texControlHover = MakeOutlinedRoundedTex(SettingsUiTheme.Colors.ControlSurfaceHover, SettingsUiTheme.Colors.BorderHover, (int)SettingsUiTheme.Metrics.RadiusControl);

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow,
                normal = { textColor = GetInterfaceAccentColor(1f) }
            };
            _hudHeadingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
                wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(),
                normal = { textColor = SettingsUiTheme.Colors.TextPrimary }
            };
            _subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Overflow,
                normal = { textColor = SettingsUiTheme.Colors.TextSecondary }
            };
            _sectionCaptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = SettingsUiTheme.Colors.TextSecondary }
            };
            _settingNameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                margin = new RectOffset(),
                padding = new RectOffset(0, 0, 2, 2),
                normal = { textColor = SettingsUiTheme.Colors.TextPrimary }
            };
            _descriptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = SettingsUiTheme.Colors.TextSecondary }
            };
            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.74f, 0.76f, 0.80f, 0.86f) }
            };
            _valueLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(0.90f, 0.92f, 0.96f, 1f) }
            };
            _footerHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.86f, 0.88f, 0.92f, 0.86f) }
            };
            _advancedBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { background = _texAccent, textColor = new Color(0.08f, 0.08f, 0.08f, 1f) },
                border = new RectOffset(6, 6, 6, 6),
                margin = new RectOffset(4, 4, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = new Vector2(0f, -1f)
            };

            _categoryButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 14,
                fontStyle = FontStyle.Normal,
                normal = { background = _texTransparent, textColor = SettingsUiTheme.Colors.TextSecondary },
                hover = { background = _texTransparent, textColor = Color.white },
                active = { background = _texTransparent, textColor = Color.white },
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(),
                clipping = TextClipping.Clip, wordWrap = false,
                border = new RectOffset(6, 6, 6, 6)
            };
            _categorySelectedStyle = new GUIStyle(_categoryButtonStyle)
            {
                normal = { background = _texSelected, textColor = SettingsUiTheme.Colors.TextPrimary },
                hover = { background = _texSelectedHover, textColor = SettingsUiTheme.Colors.TextPrimary },
                active = { background = _texSelectedHover, textColor = SettingsUiTheme.Colors.TextPrimary }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { background = _texControlSurface, textColor = SettingsUiTheme.Colors.TextPrimary },
                margin = new RectOffset(),
                hover = { background = _texControlHover, textColor = Color.white },
                active = { background = _texButtonActive, textColor = SettingsUiTheme.Colors.TextPrimary },
                padding = new RectOffset(8, 8, 2, 2),
                clipping = TextClipping.Clip, wordWrap = false,
                border = new RectOffset(9, 9, 9, 9)
            };
            _buttonDangerStyle = new GUIStyle(_buttonStyle)
            {
                normal = { background = _texReset, textColor = new Color(1f, 0.92f, 0.92f, 1f) },
                hover = { background = _texButtonHover, textColor = Color.white },
                active = { background = _texButtonActive, textColor = Color.white }
            };
            _miniButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 13,
                padding = new RectOffset(6, 6, 2, 2)
            };
            _settingMenuButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { background = _texTransparent, textColor = new Color(0.62f, 0.66f, 0.72f, 0.86f) },
                hover = { background = _texCategoryHover, textColor = Color.white },
                active = { background = _texCategoryHover, textColor = GetInterfaceAccentColor(1f) },
                padding = new RectOffset(),
                border = new RectOffset(8, 8, 8, 8),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _headerActionTextStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip,
                wordWrap = false,
                normal = { textColor = new Color(0.76f, 0.79f, 0.84f, 0.94f) },
                padding = new RectOffset(3, 3, 0, 1),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _contextMenuItemStyle = new GUIStyle(_smallStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13,
                fontStyle = FontStyle.Normal
            };
            _contextMenuItemStyle.normal.textColor = new Color(0.82f, 0.85f, 0.90f, 0.95f);
            _contextMenuDangerStyle = new GUIStyle(_contextMenuItemStyle);
            _contextMenuDangerStyle.normal.textColor = new Color(1f, 0.43f, 0.43f, 0.98f);
            _cleanSliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 4f,
                normal = { background = _texTransparent },
                hover = { background = _texTransparent },
                active = { background = _texTransparent },
                border = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 10, 10)
            };
            _cleanSliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 12f,
                fixedHeight = 12f,
                normal = { background = _texTransparent },
                hover = { background = _texTransparent },
                active = { background = _texTransparent },
                border = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _selectedValueButtonStyle = new GUIStyle(_buttonStyle)
            {
                normal = { background = _texAccent, textColor = new Color(0.09f, 0.09f, 0.09f, 1f) },
                hover = { background = _texAccent, textColor = new Color(0.09f, 0.09f, 0.09f, 1f) },
                active = { background = _texAccent, textColor = new Color(0.09f, 0.09f, 0.09f, 1f) }
            };
            _searchFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13,
                normal = { background = _texTransparent, textColor = Color.white },
                focused = { background = _texTransparent, textColor = Color.white },
                hover = { background = _texTransparent, textColor = Color.white },
                padding = new RectOffset(4, 4, 5, 5),
                border = new RectOffset(0, 0, 0, 0)
            };
            _textFieldStyle = new GUIStyle(_searchFieldStyle);
            _textFieldStyle.normal.background = _texControlSurface;
            _textFieldStyle.focused.background = _texTextField;
            _textFieldStyle.hover.background = _texControlHover;
            _textFieldStyle.focused.textColor = SettingsUiTheme.Colors.TextPrimary;
            _textFieldStyle.active.background = _texTextField;
            _textFieldStyle.active.textColor = SettingsUiTheme.Colors.TextPrimary;
            _textFieldStyle.padding = new RectOffset(12, 12, 5, 5);
            _textFieldStyle.border = new RectOffset(10, 10, 10, 10);
            _sliderNumericFieldStyle = new GUIStyle(_textFieldStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                padding = new RectOffset(7, 7, 2, 2),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _boxlessLabelStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _cardStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _texCardSurface, textColor = Color.white },
                border = new RectOffset(12, 12, 12, 12),
                padding = new RectOffset(14, 14, 9, 9),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _settingRowStyle = new GUIStyle(_cardStyle)
            {
                normal = { background = _texTransparent, textColor = Color.white },
                hover = { background = _texRowHover, textColor = Color.white },
                padding = new RectOffset(10, 8, 5, 5)
            };
            _settingRowSelectedStyle = new GUIStyle(_settingRowStyle)
            {
                normal = { background = _texCategoryHover, textColor = Color.white },
                hover = { background = _texCategoryHover, textColor = Color.white }
            };
            _searchSuggestionTitleStyle = new GUIStyle(_settingNameStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = Vector2.zero
            };
            _searchSuggestionDetailStyle = new GUIStyle(_descriptionStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = Vector2.zero
            };
            _arrowButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Normal,
                normal = { background = _texTransparent, textColor = new Color(0.64f, 0.67f, 0.71f, 0.90f) },
                hover = { background = _texCategoryHover, textColor = Color.white },
                active = { background = _texCategoryHover, textColor = Color.white },
                padding = new RectOffset(0, 0, 0, 3),
                margin = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(0, 0, 0, 0)
            };
            _gameButtonTextStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip,
                wordWrap = false,
                normal = { textColor = new Color(0.94f, 0.95f, 0.98f, 1f) },
                padding = new RectOffset(0, 0, 0, 0)
            };
            _tabTextStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Normal,
                wordWrap = false,
                clipping = TextClipping.Clip,
                normal = { textColor = SettingsUiTheme.Colors.TabTextHover },
                padding = new RectOffset(8, 8, 0, 0)
            };
            _tabCenteredTextStyle = new GUIStyle(_tabTextStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = new Vector2(0f, -1f)
            };
            _dropdownValueStyle = new GUIStyle(_valueLabelStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13,
                fontStyle = FontStyle.Normal,
                clipping = TextClipping.Clip,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0)
            };

            _scrollViewStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _texTransparent },
                border = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };

            ApplyInterfaceTextPreferences(true);
            PrepareMenuSkin();
            _lastInterfacePreferenceFrame = Time.frameCount;
        }

        private static void ReleaseStyleResources()
        {
            if (_menuSkin != null) UnityEngine.Object.Destroy(_menuSkin);
            _menuSkin = null;
            var textures = new[]
            {
                _scrollTrack, _scrollThumb, _scrollHover, _scrollPressed,
                _texButton, _texButtonHover, _texButtonActive, _texSelected, _texSelectedHover,
                _texAccent, _texReset, _texTextField, _texTransparent, _texCategoryHover,
                _texRowHover, _texCardSurface, _texControlSurface, _texControlHover
            };

            for (var i = 0; i < textures.Length; i++)
            {
                try
                {
                    if (textures[i] != null)
                        UnityEngine.Object.Destroy(textures[i]);
                }
                catch { }
            }

            _scrollTrack = _scrollThumb = _scrollHover = _scrollPressed = null;
            _texButton = null;
            _texButtonHover = null;
            _texButtonActive = null;
            _texSelected = null;
            _texSelectedHover = null;
            _texAccent = null;
            _texReset = null;
            _texTextField = null;
            _texTransparent = null;
            _texCategoryHover = null;
            _texRowHover = null;
            _texCardSurface = null;
            _texControlSurface = null;
            _texControlHover = null;

            _titleStyle = null;
            _hudHeadingStyle = null;
            _measuredPartStyle = null;
            _tacticalHudPreviewTextStyle = null;
            _subtitleStyle = null;
            _sectionCaptionStyle = null;
            _categoryButtonStyle = null;
            _categorySelectedStyle = null;
            _settingNameStyle = null;
            _descriptionStyle = null;
            _smallStyle = null;
            _valueLabelStyle = null;
            _footerHintStyle = null;
            _buttonStyle = null;
            _buttonDangerStyle = null;
            _miniButtonStyle = null;
            _selectedValueButtonStyle = null;
            _searchFieldStyle = null;
            _textFieldStyle = null;
            _sliderNumericFieldStyle = null;
            _boxlessLabelStyle = null;
            _advancedBadgeStyle = null;
            _cardStyle = null;
            _scrollViewStyle = null;
            _arrowButtonStyle = null;
            _settingRowStyle = null;
            _settingRowSelectedStyle = null;
            _searchSuggestionTitleStyle = null;
            _searchSuggestionDetailStyle = null;
            _gameButtonTextStyle = null;
            _tabTextStyle = null;
            _tabCenteredTextStyle = null;
            _dropdownValueStyle = null;
            _settingMenuButtonStyle = null;
            _headerActionTextStyle = null;
            _contextMenuItemStyle = null;
            _contextMenuDangerStyle = null;
            _cleanSliderStyle = null;
            _cleanSliderThumbStyle = null;
        }
    }
}
