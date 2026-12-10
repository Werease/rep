import { ArrowRight } from "lucide-react";
import { type ReactNode } from "react";
import { useApp } from "../../app/AppContext";
import { Button } from "../../shared/ui/Button";
import { Empty } from "../../shared/ui/Feedback";

export function Protected({ children }: { children: ReactNode }) {
  const { session, auth } = useApp();
  return session.user ? (
    <>{children}</>
  ) : (
    <div className="container auth-required">
      <Empty
        title="Здесь начинается ваша история"
        description="Войдите, чтобы публиковать проекты, общаться с продавцами и сохранять интересное."
      >
        <Button onClick={() => auth()}>
          Войти в аккаунт <ArrowRight size={16} />
        </Button>
      </Empty>
    </div>
  );
}
