import {
  ArrowUpRight,
  Check,
  Layers,
  MessageSquare,
  Plus,
  ShieldCheck,
  Sparkles,
  Upload,
} from "lucide-react";
import { Link } from "react-router-dom";

export function HowItWorks() {
  return (
    <div className="container how-page">
      <div className="page-heading">
        <div>
          <span className="section-kicker">НОВАЯ ЖИЗНЬ ВАШЕГО КОДА</span>
          <h1>
            От паузы — к возможностям<span className="blue-dot">.</span>
          </h1>
          <p>
            Соединяем тех, кто создал хорошую основу, с теми, кто видит её
            будущее.
          </p>
        </div>
      </div>
      <div className="steps-grid">
        {[
          [
            <Upload />,
            "01",
            "Поделитесь проектом",
            "Привяжите GitHub, выберите репозиторий или загрузите ZIP. Укажите цену, описание и активы.",
          ],
          [
            <ShieldCheck />,
            "02",
            "Добавьте прозрачности",
            "Запустите проверку или ИИ-ревью кода. После ручной модерации объявление появится в каталоге.",
          ],
          [
            <MessageSquare />,
            "03",
            "Найдите общий язык",
            "Обсудите проект, предложите цену и согласуйте детали во внутреннем чате.",
          ],
        ].map(([icon, num, title, text]) => (
          <div className="step-card" key={String(num)}>
            <span className="step-number">{num}</span>
            <div className="step-icon">{icon}</div>
            <h3>{title}</h3>
            <p>{text}</p>
          </div>
        ))}
      </div>
      <section id="ai" className="audit-explainer">
        <span className="section-kicker">
          <Sparkles size={16} /> ВЗГЛЯД НА КОД СО СТОРОНЫ
        </span>
        <h2>Понимать, во что вы вкладываетесь.</h2>
        <p>
          Аудит собирает наблюдаемые факты: языки, зависимости, документацию и
          признаки тестов. При настроенном провайдере и отдельном согласии
          автора модель в Selectel Token Factory анализирует фрагменты
          исходников, ищет проблемы и предлагает исправления с указанием файлов
          и строк. Код не выполняется; покрытие анализа указано в приватном
          отчёте.
        </p>
        <div className="explainer-columns">
          <div>
            <h3>
              <Check size={18} />
              Что вы увидите
            </h3>
            <ul>
              <li>Стек и распределение языков</li>
              <li>Наличие README, тестов и lock-файлов</li>
              <li>Риски, ограничения и рекомендации</li>
              <li>В ИИ-отчёте автора — цитаты кода и приоритеты исправлений</li>
              <li>Дата, тип анализа и уровень уверенности</li>
            </ul>
          </div>
          <div>
            <h3>
              <ShieldCheck size={18} />
              Границы анализа
            </h3>
            <ul>
              <li>Наличие тестов не означает, что они проходят</li>
              <li>Известные уязвимости требуют отдельной проверки</li>
              <li>Без финансовых данных рентабельность неизвестна</li>
              <li>Любой ценовой ориентир — гипотеза, а не гарантия</li>
            </ul>
          </div>
        </div>
      </section>
      <div className="info-panel">
        <Layers size={24} />
        <div>
          <h3>Что входит в MVP</h3>
          <p>
            Публикация, поиск, аудит, модерация и согласование цены в чате.
            Встроенные платежи, эскроу, автоматическая передача репозитория и
            прав появятся на следующем этапе. Пока договор, расчёты и передача
            активов проходят вне платформы.
          </p>
        </div>
      </div>
      <div className="section-bottom">
        <Link className="button" to="/catalog">
          Посмотреть проекты <ArrowUpRight size={17} />
        </Link>
        <Link className="text-link" to="/projects/new">
          Добавить свой <Plus size={16} />
        </Link>
      </div>
    </div>
  );
}
