import { useState } from "react";

const storageKey = "anybyte-cookie-consent";

export function CookieNotice() {
  const [visible, setVisible] = useState(() => {
    try {
      return localStorage.getItem(storageKey) !== "accepted";
    } catch {
      return true;
    }
  });
  const accept = () => {
    try {
      localStorage.setItem(storageKey, "accepted");
    } catch {
      // Dismissing the notice still works when browser storage is unavailable.
    }
    setVisible(false);
  };
  if (!visible) return null;
  return (
    <aside
      className="cookie-notice"
      role="dialog"
      aria-label="Уведомление о cookie"
    >
      <div>
        <strong>Мы используем cookie</strong>
        <p>Они нужны для работы входа, сессии и сохранения настроек сайта.</p>
      </div>
      <button className="button small" onClick={accept}>
        Понятно
      </button>
    </aside>
  );
}
