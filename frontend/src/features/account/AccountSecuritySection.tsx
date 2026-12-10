import { ShieldCheck } from "lucide-react";
import { useState, type FormEvent } from "react";
import { useApp } from "../../app/AppContext";
import { post } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";
import { EmailCodeForm } from "./EmailCodeForm";
import type { EmailFlow } from "./emailTypes";

export function AccountSecuritySection() {
  const { session, refresh, toast } = useApp();
  const [mode, setMode] = useState<"password" | "email">("password");
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [email, setEmail] = useState("");
  const [flow, setFlow] = useState<EmailFlow>();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      setFlow(
        await post(
          "/security/" + mode,
          mode === "password"
            ? { currentPassword, newPassword }
            : { currentPassword, email },
        ),
      );
      setCurrentPassword("");
      setNewPassword("");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  return (
    <section className="form-section account-security">
      <h2>
        <ShieldCheck size={21} /> Безопасность аккаунта
      </h2>
      <p className="muted">
        Подтверждайте вход кодом из письма. После смены пароля или почты
        остальные устройства потребуют повторного входа.
      </p>
      {!session.emailSecurityEnabled ? (
        <p className="hint">
          Почтовые подтверждения ещё не включены администратором.
        </p>
      ) : flow ? (
        <EmailCodeForm
          initialFlow={flow}
          onBack={() => setFlow(undefined)}
          onDone={async () => {
            setFlow(undefined);
            await refresh();
            toast("Данные входа обновлены");
          }}
        />
      ) : (
        <>
          <div className="segmented">
            {(["password", "email"] as const).map((value) => (
              <button
                key={value}
                type="button"
                className={mode === value ? "active" : ""}
                disabled={busy}
                onClick={() => {
                  setMode(value);
                  setError("");
                  setCurrentPassword("");
                  setNewPassword("");
                }}
              >
                {value === "password" ? "Сменить пароль" : "Сменить почту"}
              </button>
            ))}
          </div>
          {error && <ErrorBox>{error}</ErrorBox>}
          <form className="form-stack" onSubmit={submit}>
            {session.user?.hasPassword !== false && (
              <label>
                Текущий пароль
                <input
                  required
                  type="password"
                  autoComplete="current-password"
                  maxLength={128}
                  value={currentPassword}
                  onChange={(e) => setCurrentPassword(e.target.value)}
                  disabled={busy}
                />
              </label>
            )}
            {mode === "password" ? (
              <label>
                Новый пароль
                <input
                  required
                  type="password"
                  autoComplete="new-password"
                  minLength={10}
                  maxLength={128}
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  disabled={busy}
                  placeholder="Не менее 10 символов"
                />
              </label>
            ) : (
              <label>
                Новый email
                <input
                  required
                  type="email"
                  autoComplete="email"
                  maxLength={254}
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  disabled={busy}
                />
              </label>
            )}
            <Button type="submit" disabled={busy}>
              {busy ? "Отправляем…" : "Продолжить с кодом"}
            </Button>
          </form>
        </>
      )}
    </section>
  );
}
