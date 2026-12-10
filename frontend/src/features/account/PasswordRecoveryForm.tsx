import { useState, type FormEvent } from "react";
import { post } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";

type Step = "email" | "code" | "password";

export function PasswordRecoveryForm({
  initialEmail,
  onBack,
  onSuccess,
}: {
  initialEmail: string;
  onBack: () => void;
  onSuccess: () => Promise<void>;
}) {
  const [step, setStep] = useState<Step>("email");
  const [email, setEmail] = useState(initialEmail);
  const [code, setCode] = useState("");
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [sentAt, setSentAt] = useState(0);

  async function sendCode() {
    await post("/security/recovery/start", { email: email.trim() });
    setCode("");
    setSentAt(Date.now());
    setStep("code");
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    setError("");
    setBusy(true);
    try {
      if (step === "email") await sendCode();
      else if (step === "code") {
        await post("/security/recovery/verify", { code });
        setCode("");
        setStep("password");
      } else {
        if (confirmation !== password) throw new Error("Пароли не совпадают.");
        await post("/security/recovery/password", { newPassword: password });
        await onSuccess();
      }
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  async function resend() {
    if (Date.now() - sentAt < 60_000) {
      setError(
        "Запросить новый код можно через минуту после предыдущей отправки.",
      );
      return;
    }
    setBusy(true);
    setError("");
    try {
      await sendCode();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="form-stack" onSubmit={submit}>
      {step === "email" && (
        <label>
          Почта, привязанная к аккаунту
          <input
            type="email"
            autoComplete="email"
            required
            maxLength={254}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
      )}
      {step === "code" && (
        <>
          <p>
            Если к адресу {email.trim()} привязан аккаунт, на него придёт
            письмо. Введите код в течение 10 минут.
          </p>
          <label>
            Код из письма
            <input
              type="text"
              inputMode="numeric"
              autoComplete="one-time-code"
              pattern="[0-9]{6}"
              maxLength={6}
              required
              value={code}
              onChange={(e) => setCode(e.target.value)}
            />
          </label>
        </>
      )}
      {step === "password" && (
        <>
          <label>
            Новый пароль
            <input
              type="password"
              autoComplete="new-password"
              minLength={10}
              maxLength={128}
              required
              placeholder="Не менее 10 символов"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </label>
          <label>
            Повторите новый пароль
            <input
              type="password"
              autoComplete="new-password"
              required
              value={confirmation}
              onChange={(e) => setConfirmation(e.target.value)}
            />
          </label>
        </>
      )}
      {error && <ErrorBox>{error}</ErrorBox>}
      <Button type="submit" disabled={busy}>
        {busy
          ? "Подождите…"
          : step === "email"
            ? "Отправить код"
            : step === "code"
              ? "Проверить код"
              : "Сохранить пароль и войти"}
      </Button>
      {step === "code" && (
        <>
          <button
            type="button"
            className="text-link"
            disabled={busy}
            onClick={resend}
          >
            Отправить код ещё раз
          </button>
          <button
            type="button"
            className="text-link"
            disabled={busy}
            onClick={() => {
              setStep("email");
              setError("");
            }}
          >
            Изменить адрес
          </button>
        </>
      )}
      <button
        type="button"
        className="text-link"
        disabled={busy}
        onClick={onBack}
      >
        Вернуться ко входу
      </button>
    </form>
  );
}
