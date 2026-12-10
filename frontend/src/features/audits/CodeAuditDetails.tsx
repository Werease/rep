import type { Report } from "./types";

const severityLabels = {
  critical: "Критический",
  high: "Высокий",
  medium: "Средний",
  low: "Низкий",
  info: "Информация",
};

const confidenceLabels = { high: "высокая", medium: "средняя", low: "низкая" };

const categoryLabels: Record<string, string> = {
  security: "Безопасность",
  correctness: "Логика",
  architecture: "Архитектура",
  performance: "Производительность",
  tests: "Тесты",
  dependencies: "Зависимости",
  maintainability: "Сопровождение",
};

export function CodeAuditDetails({ ai }: { ai: NonNullable<Report["ai"]> }) {
  return (
    <section className="report-section code-audit-details">
      <h3>ИИ-ревью исходного кода</h3>
      <p className="hint">
        {ai.provider} · {ai.model} ·{" "}
        {ai.status === "completed"
          ? "Пакеты обработаны"
          : ai.status === "partial"
            ? "Частичный результат"
            : "Анализ ИИ недоступен"}
      </p>
      <div className="code-audit-metrics">
        <span>
          <b>
            {ai.reviewedFiles ?? 0} / {ai.eligibleFiles ?? 0}
          </b>{" "}
          файлов затронуто
        </span>
        <span>
          <b>{(ai.reviewedCharacters ?? 0).toLocaleString("ru-RU")}</b> символов
          рассмотрено
        </span>
        <span>
          <b>
            {ai.completedBatches ?? 0} / {ai.totalBatches ?? 0}
          </b>{" "}
          пакетов обработано
        </span>
        <span>
          <b>{ai.redactedLines ?? 0}</b> строк замаскировано
        </span>
      </div>
      <p className="hint">
        Исключено файлов: {ai.excludedFiles ?? 0}. Не вошли полностью из-за
        лимитов: {ai.truncatedFiles ?? 0}. Даже обработанный файл может быть
        рассмотрен частично; точные диапазоны указаны ниже.
      </p>
      {ai.errors?.map((error, i) => (
        <p className="code-audit-warning" key={i}>
          {error}
        </p>
      ))}
      {ai.summaries?.map((summary, i) => (
        <p key={i}>{summary}</p>
      ))}
      <h4>
        {ai.completedBatches
          ? `Проблемы и рекомендации · ${ai.findings?.length ?? 0}`
          : "Проверка кода не завершена"}
      </h4>
      {!!ai.findings?.length && (
        <p className="hint">
          Цитаты и номера строк сверены с переданным кодом. Выводы ИИ и их
          приоритеты требуют проверки человеком.
        </p>
      )}
      {!ai.completedBatches && (
        <p>
          Ни один пакет не завершён. Выводов о проблемах кода нет; ниже
          сохранены только статические факты.
        </p>
      )}
      {ai.completedBatches
        ? !ai.findings?.length && (
            <p>
              В рассмотренных фрагментах ИИ не сообщил обоснованных проблем. Это
              не подтверждает отсутствие ошибок или уязвимостей.
            </p>
          )
        : null}
      {ai.findings?.map((finding, i) => (
        <article
          className="code-finding"
          key={`${finding.path}:${finding.startLine}:${i}`}
        >
          <div className="code-finding-heading">
            <span className={`code-severity severity-${finding.severity}`}>
              {severityLabels[finding.severity]}
            </span>
            <span className="hint">
              {categoryLabels[finding.category] ?? finding.category}
            </span>
          </div>
          <h4>{finding.title}</h4>
          <p className="code-location">
            <code>
              {finding.path}:{finding.startLine}
              {finding.endLine !== finding.startLine
                ? `–${finding.endLine}`
                : ""}
            </code>
          </p>
          <pre className="code-evidence">
            <code>{finding.evidence}</code>
          </pre>
          <p>{finding.explanation}</p>
          <p>
            <b>Последствия:</b> {finding.impact}
          </p>
          <p>
            <b>Как исправить и проверить:</b> {finding.recommendation}
          </p>
          <p className="hint">
            Уверенность ИИ: {confidenceLabels[finding.confidence]}. Объём
            исправления — гипотеза: {finding.effort}
          </p>
        </article>
      ))}
      {!!ai.recommendations?.length && (
        <>
          <h4>План дальнейшей проверки</h4>
          <ul>
            {ai.recommendations.map((text, i) => (
              <li key={i}>{text}</li>
            ))}
          </ul>
        </>
      )}
      {!!ai.assumptions?.length && (
        <>
          <h4>Предположения и ограничения контекста</h4>
          <ul>
            {ai.assumptions.map((text, i) => (
              <li key={i}>{text}</li>
            ))}
          </ul>
        </>
      )}
      <details className="code-audit-coverage">
        <summary>Рассмотренные файлы и строки</summary>
        {(ai.reviewedRanges ?? ai.reviewedPaths)?.length ? (
          <ul>
            {(ai.reviewedRanges ?? ai.reviewedPaths)?.map((path, i) => (
              <li key={i}>
                <code>{path}</code>
              </li>
            ))}
          </ul>
        ) : (
          <p>Рассмотренных диапазонов нет.</p>
        )}
        {ai.snapshotSha256 && (
          <p className="hint">
            SHA-256 архива: <code>{ai.snapshotSha256}</code>
          </p>
        )}
      </details>
      <p className="hint">
        Код не запускался. Внешние базы уязвимостей не проверялись. Отчёт
        доступен только автору аудита.
      </p>
    </section>
  );
}
