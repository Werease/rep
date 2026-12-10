import { AlertTriangle, CheckCircle2, FileText, Sparkles } from "lucide-react";
import { date, money } from "../../shared/lib/format";
import { CodeAuditDetails } from "./CodeAuditDetails";
import type { Report } from "./types";

export function AuditReport({ report: r }: { report: Report }) {
  return (
    <div className="audit-report">
      <div className="audit-report-banner">
        <Sparkles size={23} />
        <div>
          <h3>
            {r.mode === "demo"
              ? "Демонстрационный отчёт"
              : r.mode === "ai-code"
                ? "ИИ-аудит исходного кода"
                : r.mode === "ai-assisted"
                  ? "Статические факты с объяснением ИИ"
                  : "Статический отчёт"}
          </h3>
          <p>{r.coverage}</p>
        </div>
        <span>
          {r.score}
          <small>/100</small>
          <small>комплектация</small>
        </span>
      </div>
      <div className="report-meta">
        <span>
          Дата: <b>{date(r.date)}</b>
        </span>
        <span>
          Уверенность: <b>{r.confidence}</b>
        </span>
        {r.commitSha && (
          <span>
            Commit: <code>{r.commitSha}</code>
          </span>
        )}
      </div>
      {r.ai?.status && <CodeAuditDetails ai={r.ai} />}
      {[
        ["Наблюдаемые факты", r.facts, "facts"],
        ["Сильные стороны", r.strengths, "strengths"],
        ["Риски и ограничения", r.risks, "risks"],
        ["Рекомендации", r.recommendations, "recommendations"],
        ["Сценарии монетизации · гипотезы", r.monetization, "monetization"],
      ].map(([title, items, kind]) => (
        <section key={String(kind)} className={"report-section " + kind}>
          <h3>
            {kind === "risks" ? (
              <AlertTriangle size={18} />
            ) : kind === "strengths" ? (
              <CheckCircle2 size={18} />
            ) : (
              <FileText size={18} />
            )}{" "}
            {String(title)}
          </h3>
          <ul>
            {(items as string[]).map((text, i) => (
              <li key={i}>{text}</li>
            ))}
          </ul>
        </section>
      ))}
      <section className="report-section">
        <h3>Объём доработок</h3>
        <p>{r.effort}</p>
      </section>
      <section className="report-section valuation">
        <h3>Ориентир стоимости</h3>
        {r.valuation.low != null && r.valuation.high != null ? (
          <strong>
            {money(r.valuation.low)} — {money(r.valuation.high)}
          </strong>
        ) : (
          <strong>Недостаточно данных</strong>
        )}
        <p>{r.valuation.explanation}</p>
        <p>{r.profitability}</p>
      </section>
      {r.ai && !r.ai.status && (
        <section className="report-section">
          <h3>
            <Sparkles size={18} />
            Объяснение ИИ · гипотезы
          </h3>
          <p>{r.ai.summary || r.ai.error}</p>
          {r.ai.recommendations?.map((text, i) => (
            <p key={i}>{text}</p>
          ))}
          {r.ai.assumptions?.map((text, i) => (
            <p className="muted" key={i}>
              Предположение: {text}
            </p>
          ))}
        </section>
      )}
      <p className="hint">
        Код не выполнялся. Аудит не подтверждает юридическую чистоту, отсутствие
        уязвимостей и будущие доходы.
      </p>
    </div>
  );
}
