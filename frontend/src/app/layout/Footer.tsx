import { HelpCircle } from "lucide-react";
import { Link, useNavigate } from "react-router-dom";
import { post } from "../../shared/api/client";
import { Brand } from "../../shared/ui/Brand";
import { useApp } from "../AppContext";

export function Footer() {
  const { session, run, toast } = useApp();
  const nav = useNavigate();
  const support = () =>
    run(async () => {
      try {
        const c = await post("/conversations", {
          subject: "Вопрос по платформе",
        });
        nav("/messages/" + c.id);
      } catch (e) {
        toast((e as Error).message);
      }
    });
  return (
    <footer className="footer">
      <div className="container footer-top">
        <div>
          <Link to="/">
            <Brand />
          </Link>
          <p>
            У каждой идеи есть будущее.
            <br />У каждого байта — значение.
          </p>
        </div>
        <div className="footer-links">
          <Link to="/catalog">Каталог</Link>
          <Link to="/projects/new">Продать проект</Link>
          <Link to="/how-it-works">Как это работает</Link>
          <button onClick={support}>
            <HelpCircle size={15} />
            Поддержка
          </button>
        </div>
        <div className="footer-note">
          <span>Сделано для тех, кто создаёт.</span>
          <p>
            MVP: обсуждение и согласование цены.
            <br />
            Оплата и передача прав — вне платформы.
          </p>
        </div>
      </div>
      <div className="container footer-bottom">
        <span>© {new Date().getFullYear()} anybyte</span>
        <span>
          {session.demo
            ? "Демонстрационный режим · данные вымышлены"
            : "Код с продолжением"}{" "}
          <span className="footer-asterisk">✳</span>
        </span>
      </div>
    </footer>
  );
}
