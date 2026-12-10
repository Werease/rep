import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api } from "../../shared/api/client";
import { ErrorBox } from "../../shared/ui/Feedback";
import { EmailCodeForm } from "./EmailCodeForm";
import type { EmailFlow } from "./emailTypes";

export function EmailLoginPage() {
  const { refresh } = useApp();
  const navigate = useNavigate();
  const [flow, setFlow] = useState<EmailFlow>();
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true;
    api<EmailFlow>("/security/pending")
      .then((value) => {
        if (active) setFlow(value);
      })
      .catch((e) => {
        if (active) setError((e as Error).message);
      });
    return () => {
      active = false;
    };
  }, []);
  return (
    <div className="container email-login-page">
      <section className="form-section">
        {error ? (
          <ErrorBox>{error}</ErrorBox>
        ) : flow ? (
          <EmailCodeForm
            initialFlow={flow}
            onDone={async () => {
              await refresh();
              navigate("/profile", { replace: true });
            }}
          />
        ) : (
          <p role="status">Загружаем подтверждение…</p>
        )}
        <button className="text-link" onClick={() => navigate("/")}>
          На главную
        </button>
      </section>
    </div>
  );
}
