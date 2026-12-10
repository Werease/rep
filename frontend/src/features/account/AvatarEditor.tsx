import { Camera, Trash2 } from "lucide-react";
import { useRef, useState } from "react";
import { useApp } from "../../app/AppContext";
import { api, upload } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";

export function AvatarEditor() {
  const { session, refresh, toast } = useApp();
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function save(file?: File) {
    setError("");
    if (file && (file.size === 0 || file.size > 5 * 1024 * 1024)) {
      setError("Выберите непустое изображение размером до 5 МБ.");
      return;
    }
    setBusy(true);
    try {
      if (file) await upload("/profile/avatar", file);
      else await api("/profile/avatar", { method: "DELETE" });
      await refresh();
      toast(file ? "Фото профиля обновлено" : "Фото профиля удалено");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="avatar-editor" aria-busy={busy}>
      <input
        ref={input}
        type="file"
        accept="image/png,image/jpeg,.png,.jpg,.jpeg"
        aria-label="Фото профиля"
        hidden
        disabled={busy}
        onChange={(e) => {
          const file = e.currentTarget.files?.[0];
          e.currentTarget.value = "";
          if (file) void save(file);
        }}
      />
      <div className="avatar-editor-actions">
        <Button
          variant="secondary"
          type="button"
          disabled={busy}
          onClick={() => input.current?.click()}
        >
          <Camera size={15} />
          {busy
            ? "Сохраняем…"
            : session.user?.avatarUrl
              ? "Изменить фото"
              : "Загрузить фото"}
        </Button>
        {session.user?.avatarUrl && (
          <Button
            variant="secondary"
            type="button"
            disabled={busy}
            onClick={() => void save()}
            aria-label="Удалить фото профиля"
          >
            <Trash2 size={15} />
          </Button>
        )}
      </div>
      <small>PNG или JPEG до 5 МБ. Фото видно всем.</small>
      {error && <ErrorBox>{error}</ErrorBox>}
    </div>
  );
}
