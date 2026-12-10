import { ArrowRight, ArrowUpRight, Github } from "lucide-react";
import { useState } from "react";
import { useApp } from "../../app/AppContext";
import { post } from "../../shared/api/client";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";
import { Modal } from "../../shared/ui/Modal";
import { EmailCodeForm } from "./EmailCodeForm";
import { PasswordRecoveryForm } from "./PasswordRecoveryForm";
import type { EmailFlow } from "./emailTypes";

export function AuthModal({
  onClose,
  onSuccess,
}: {
  onClose: () => void;
  onSuccess: () => Promise<void>;
}) {
  const { session, refresh } = useApp();
  const [emailFlow, setEmailFlow] = useState<EmailFlow>();
  const [recovering, setRecovering] = useState(false);
  const [tab, setTab] = useState("login"),
    [email, setEmail] = useState(""),
    [password, setPassword] = useState(""),
    [name, setName] = useState(""),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      const result = await post(
        "/auth/" + (tab === "login" ? "login" : "register"),
        {
          email,
          password,
          name,
        },
      );
      if (result.requiresCode) {
        setPassword("");
        await refresh();
        setEmailFlow(result);
      } else await onSuccess();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  const demo = async (persona: string) => {
    setBusy(true);
    setError("");
    try {
      await post("/auth/demo/" + persona);
      await onSuccess();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  if (recovering)
    return (
      <Modal title="Восстановление пароля" onClose={onClose}>
        <PasswordRecoveryForm
          initialEmail={email}
          onSuccess={onSuccess}
          onBack={() => setRecovering(false)}
        />
      </Modal>
    );
  if (emailFlow)
    return (
      <Modal title="Подтверждение входа" onClose={onClose}>
        <EmailCodeForm
          initialFlow={emailFlow}
          onDone={onSuccess}
          onBack={() => setEmailFlow(undefined)}
        />
      </Modal>
    );
  return (
    <Modal
      title={tab === "login" ? "Рады видеть вас снова" : "Начните новую главу"}
      onClose={onClose}
    >
      <p className="muted">Хорошие проекты находят своих людей.</p>
      <div className="segmented">
        <button
          className={tab === "login" ? "active" : ""}
          onClick={() => setTab("login")}
        >
          Вход
        </button>
        <button
          className={tab === "register" ? "active" : ""}
          onClick={() => setTab("register")}
        >
          Регистрация
        </button>
      </div>
      {error && <ErrorBox>{error}</ErrorBox>}
      <form className="form-stack" onSubmit={submit}>
        {tab === "register" && (
          <label>
            Ваше имя
            <input
              required
              minLength={2}
              maxLength={100}
              value={name}
              onChange={(e) => setName(e.target.value)}
              autoComplete="name"
              placeholder="Александр Морозов"
            />
          </label>
        )}
        <label>
          Email
          <input
            required
            type="email"
            autoComplete="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="you@example.com"
          />
        </label>
        <label>
          Пароль
          <input
            required
            type="password"
            minLength={tab === "register" ? 10 : 1}
            maxLength={128}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete={tab === "login" ? "current-password" : "new-password"}
            placeholder={
              tab === "register" ? "Не менее 10 символов" : "Ваш пароль"
            }
          />
        </label>
        <Button type="submit" disabled={busy}>
          {busy ? "Подождите…" : tab === "login" ? "Войти" : "Создать аккаунт"}
          <ArrowRight size={16} />
        </Button>
      </form>
      {tab === "login" && (
        <button
          className="text-link"
          disabled={busy}
          onClick={() => {
            setPassword("");
            setError("");
            setRecovering(true);
          }}
        >
          Забыли пароль?
        </button>
      )}
      <div className="auth-divider">для продавцов</div>
      {session.githubConfigured ? (
        <a className="button secondary full-width" href="/api/github/start">
          <Github size={18} />
          Войти через GitHub
        </a>
      ) : (
        <p className="hint">
          <Github size={16} />
          GitHub подключается ключами приложения на сервере. Для покупки он не
          требуется.
        </p>
      )}
      {session.demo && !session.emailSecurityEnabled && (
        <div className="demo-auth">
          <strong>Попробовать без регистрации</strong>
          <p>Демонстрационные аккаунты</p>
          <div>
            {[
              ["buyer", "Покупатель"],
              ["seller", "Продавец"],
              ["moderator", "Модератор"],
              ["admin", "Администратор"],
            ].map(([role, label]) => (
              <button
                disabled={busy}
                key={role}
                onClick={() => void demo(role)}
              >
                {label}
                <ArrowUpRight size={14} />
              </button>
            ))}
          </div>
        </div>
      )}
    </Modal>
  );
}
