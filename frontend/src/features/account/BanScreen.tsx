import { Clock, LogOut, Shield } from "lucide-react";
import { useEffect, useState } from "react";
import { Button } from "../../shared/ui/Button";
import type { User } from "./types";

export const banDate = (value: string) =>
  new Intl.DateTimeFormat("ru-RU", {
    day: "numeric",
    month: "long",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    timeZoneName: "short",
  }).format(new Date(value));

export function BanScreen({
  user,
  refresh,
  logout,
}: {
  user: User;
  refresh: () => Promise<unknown>;
  logout: () => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const until = user.ban?.until;
  useEffect(() => {
    if (!until) return;
    const remaining = new Date(until).getTime() - Date.now();
    if (remaining > 2_147_000_000) return; // Long bans are also checked by session polling.
    const timer = setTimeout(
      () => void refresh(),
      Math.max(1000, remaining + 500),
    );
    return () => clearTimeout(timer);
  }, [until, refresh]);
  const act = async (action: () => Promise<unknown>) => {
    setBusy(true);
    setError("");
    try {
      await action();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  return (
    <section className="ban-screen container" aria-labelledby="ban-heading">
      <div className="ban-card">
        <span className="ban-icon">
          <Shield size={30} />
        </span>
        <span className="section-kicker">ДОСТУП К АККАУНТУ ОГРАНИЧЕН</span>
        <h1 id="ban-heading">
          {until ? "Временная блокировка" : "Аккаунт заблокирован"}
        </h1>
        <p className="muted">
          {user.name}, вы вошли в аккаунт {user.email}. На время блокировки
          действия на платформе недоступны.
        </p>
        <dl className="ban-details">
          <div>
            <dt>Причина</dt>
            <dd>
              {user.ban?.reason ||
                "Аккаунт заблокирован администрацией платформы."}
            </dd>
          </div>
          {user.ban?.startedAt && (
            <div>
              <dt>Начало блокировки</dt>
              <dd>{banDate(user.ban.startedAt)}</dd>
            </div>
          )}
          <div>
            <dt>
              <Clock size={16} /> Срок блокировки
            </dt>
            <dd>
              {until ? (
                <>
                  До <time dateTime={until}>{banDate(until)}</time>
                </>
              ) : (
                "Бессрочно — до решения администрации"
              )}
            </dd>
          </div>
        </dl>
        <p className="muted">
          {until
            ? "Доступ восстановится автоматически по окончании срока. Эта страница обновит статус без повторного входа."
            : "После снятия блокировки доступ восстановится без повторного входа."}
        </p>
        {error && (
          <p role="alert" className="danger">
            {error}
          </p>
        )}
        <div className="ban-actions">
          <Button disabled={busy} onClick={() => void act(refresh)}>
            {busy ? "Проверяем…" : "Проверить статус"}
          </Button>
          <Button
            variant="secondary"
            disabled={busy}
            onClick={() => void act(logout)}
          >
            <LogOut size={16} /> Выйти из аккаунта
          </Button>
        </div>
      </div>
    </section>
  );
}
