using Anybyte.Models;
namespace Anybyte.Servises;
public static class AuditReportFactory
{
    public static object CreateDemo(Project project) => new
    {
        mode = "demo",
        score = project.AuditScore ?? 82,
        confidence = "Демонстрационный пример",
        coverage = "Синтетические данные. Репозиторий не анализировался.",
        date = DateTime.UtcNow,
        commitSha = (string? )null,
        facts = new[]
        {
            "Это демонстрационный отчёт для знакомства с интерфейсом."
        },
        strengths = new[]
        {
            "Пример: модульная структура и типизация.",
            "Пример: документация по развёртыванию."
        },
        risks = new[]
        {
            "Пример: отсутствуют интеграционные тесты.",
            "Пример: сторонние лицензии требуют проверки."
        },
        recommendations = new[]
        {
            "Проверить основные пользовательские сценарии.",
            "Провести независимую проверку прав и зависимостей."
        },
        effort = "Пример: 40–80 часов; оценка вымышлена.",
        valuation = new
        {
            low = (int)(project.Price * .7m),
            high = (int)(project.Price * 1.25m),
            explanation = "Вымышленный диапазон для демо. Не рыночная оценка и не гарантия сделки."
        },
        profitability = "Данных о выручке, расходах и спросе нет. Реальную рентабельность определить невозможно.",
        monetization = new[]
        {
            "Гипотеза: SaaS-подписка.",
            "Гипотеза: лицензия для команд; спрос не проверен."
        }
    };
}
