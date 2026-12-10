import { MailCheck } from "lucide-react";
import { useEffect, useState, type FormEvent } from "react";
import { post } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";
import type { EmailFlow } from "./emailTypes";

export function EmailCodeForm({
  initialFlow,
  onDone,
  onBack,
}: {
  initialFlow: EmailFlow;
  onDone: () => Promise<void>;
  onBack?: () => void;
}) {
  const [flow, setFlow] = useState(initialFlow);
  const [code, setCode] = useState("");
  const [email, setEmail] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [resendAt, setResendAt] = useState(() => Date.now() + 60000);
  const [now, setNow] = useState(Date.now());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);
  const seconds = Math.max(0, Math.ceil((resendAt - now) / 1000));
  const changeFlow = (next: EmailFlow) => {
    setFlow(next);
    setCode("");
    setResendAt(Date.now() + 60000);
  };
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const result = await post(
        flow.emailRequired ? "/security/enrol-email" : "/security/confirm",
        flow.emailRequired ? { email } : { code },
      );
      if (result.requiresCode) changeFlow(result);
      else await onDone();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  const resend = async () => {
    setBusy(true);
    setError("");
    try {
      changeFlow(await post("/security/resend"));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  return (
    <div className="email-verification">
      <div className="security-symbol">
        <MailCheck size={28} />
      </div>
      <h2>
        {flow.emailRequired
          ? "Добавьте почту для входа"
          : flow.purpose === "change-email-old"
            ? "Подтвердите прежнюю почту"
            : flow.purpose === "change-email-new"
              ? "Подтвердите новую почту"
              : "Проверьте вашу почту"}
      </h2>
      <p className="muted">
        {flow.emailRequired ? (
          "У этого GitHub-аккаунта ещё нет адреса в Anybyte. Подтвердите почту, чтобы завершить вход."
        ) : (
          <>
            Отправили код с {flow.sender} на <strong>{flow.maskedEmail}</strong>
            . Он действует 10 минут. Проверьте также папку «Спам».
          </>
        )}
      </p>
      {error && <ErrorBox>{error}</ErrorBox>}
      <form className="form-stack" onSubmit={submit}>
        {flow.emailRequired ? (
          <label>
            Email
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
        ) : (
          <label>
            Код из письма
            <input
              className="verification-code"
              required
              inputMode="numeric"
              autoComplete="one-time-code"
              pattern="[0-9]{6}"
              maxLength={6}
              value={code}
              onChange={(e) => setCode(e.target.value.replace(/[^0-9]/g, ""))}
              disabled={busy}
              autoFocus
              placeholder="000000"
            />
          </label>
        )}
        <Button type="submit" disabled={busy}>
          {busy
            ? "Подождите…"
            : flow.emailRequired
              ? "Отправить код"
              : "Подтвердить"}
        </Button>
      </form>
      {!flow.emailRequired && (
        <button
          type="button"
          className="text-link"
          disabled={busy || seconds > 0}
          onClick={() => void resend()}
        >
          {seconds > 0
            ? `Повторить отправку через ${seconds} с`
            : "Отправить новый код"}
        </button>
      )}
      {onBack && (
        <button
          type="button"
          className="text-link"
          disabled={busy}
          onClick={onBack}
        >
          Назад
        </button>
      )}
      <p className="hint">
        Новый код отменяет предыдущий. После пяти ошибок начните подтверждение
        заново.
      </p>
    </div>
  );
}
