import { useCallback, useEffect } from 'react';
import { useSelector } from 'react-redux';
import AppState from 'App/State/AppState';
import useTheme from 'Helpers/Hooks/useTheme';
import themes from 'Styles/Themes';

function ApplyTheme() {
  const theme = useTheme();
  const selectedTheme =
    useSelector((state: AppState) => state.settings.ui.item.theme) ??
    window.Radarr.theme;

  const updateCSSVariables = useCallback(() => {
    Object.entries(themes[theme]).forEach(([key, value]) => {
      document.documentElement.style.setProperty(`--${key}`, value);
    });
  }, [theme]);

  // On Component Mount and Component Update
  useEffect(() => {
    updateCSSVariables();
  }, [updateCSSVariables, theme]);

  useEffect(() => {
    document.documentElement.style.colorScheme = theme;
    document
      .querySelector('meta[name="color-scheme"]')
      ?.setAttribute('content', theme);
    window.localStorage.setItem('colorSchemeTheme', selectedTheme);
  }, [theme, selectedTheme]);

  return null;
}

export default ApplyTheme;
