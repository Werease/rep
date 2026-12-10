using Anybyte.Models;
using Anybyte.Serialization;
using Anybyte.Servises;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Data;
public static class Seed
{
    public static async Task Run(AppDb db, bool demo)
    {
        await DatabaseMigrations.ApplyAsync(db);
        if (!demo || await db.Users.AnyAsync())
            return;
        User Make(
            string name,
            string email,
            string bio,
            string? github = null,
            string role = "User")
        {
            var user = new User
            {
                Name = name,
                Email = email,
                Bio = bio,
                Role = role,
                DemoGitHub = github != null,
                GitHubLogin = github
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "AnybyteDemo2026!");
            return user;
        }

        var seller = Make("Александр Морозов", "seller@anybyte.demo", "Fullstack-разработчик. Создаю полезные продукты и даю хорошим идеям второй шанс.", "alexmorozov");
        var buyer = Make("Мария Волкова", "buyer@anybyte.demo", "Ищу интересный проект для небольшой команды.");
        var admin = Make("Команда Anybyte", "admin@anybyte.demo", "Поддержка платформы", null, "Admin");
        var mod = Make("Модератор", "moderator@anybyte.demo", "Проверка объявлений", null, "Moderator");
        var other = Make("Никита Соколов", "nikita@anybyte.demo", "Делаю инструменты для разработчиков.", "nikitasokolov");
        db.Users.AddRange(seller, buyer, admin, mod, other);
        Project P(
            string title,
            string tagline,
            decimal price,
            string category,
            string stage,
            string cover,
            string[] stack,
            Dictionary<string, decimal> languages,
            int score,
            bool featured = false,
            User? owner = null) => new()
        {
            Title = title,
            Tagline = tagline,
            Description = tagline + "\n\nПроект создавался для решения повседневных задач и уже включает основные пользовательские сценарии. Это демонстрационное объявление: данные, аудит и показатели вымышлены.\n\nПочему продаю\nПереключился на новый продукт и ищу команду, которая продолжит развитие. Передам исходный код, помогу разобраться в архитектуре и отвечу на вопросы по запуску.\n\nВозможности\n• Авторизация и личный кабинет\n• Адаптивный интерфейс\n• API и документация по развёртыванию\n• Настройки и управление данными",
            Price = price,
            Category = category,
            Stage = stage,
            Cover = cover,
            StackJson = DataJson.Encode(stack),
            LanguagesJson = DataJson.Encode(languages),
            AuditScore = score,
            AuditAt = DateTime.UtcNow.AddDays(-2),
            AuditSummary = "Демо-аудит · хорошая основа для развития",
            Featured = featured,
            SellerId = (owner ?? seller).Id,
            Review = "approved",
            Source = "demo",
            RightsConfirmed = true,
            License = "Демонстрация: передача исключительных прав по отдельному договору",
            Dependencies = "Демонстрационные сведения. Лицензии зависимостей не проверены.",
            AssetsJson = DataJson.Encode(new[] { "Исходный код", "Документация", "Дизайн в Figma", "Помощь с запуском" }),
            CodeUpdatedAt = DateTime.UtcNow.AddDays(-18),
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            Views = 125
        };
        var projects = new[]
        {
            P("Orbit Analytics", "Веб-аналитика без cookies. Дашборды, события и всё, что нужно, чтобы понимать пользователей.", 89000, "SaaS", "Готовый продукт", "orbit", ["Next.js", "PostgreSQL", "Prisma"], new() { { "TypeScript", 78 }, { "CSS", 14 }, { "JavaScript", 8 } }, 92, true),
            P("Formly", "Конструктор форм, которые хочется заполнять. Логика, интеграции и красивый результат.", 45000, "SaaS", "MVP", "formly", ["React", "Node.js", "MongoDB"], new() { { "TypeScript", 65 }, { "JavaScript", 25 }, { "CSS", 10 } }, 86, true),
            P("NeuroDesk", "Единое рабочее пространство для работы с ИИ. Промпты, документы и командный доступ.", 125000, "ИИ и ML", "MVP", "neuro", ["React", "FastAPI", "OpenAI"], new() { { "Python", 52 }, { "TypeScript", 40 }, { "CSS", 8 } }, 88, true),
            P("Flowboard", "Лёгкий таск-менеджер для небольших команд. Канбан, календарь и никаких лишних действий.", 62000, "Инструменты", "Готовый продукт", "flow", ["Vue", "NestJS", "PostgreSQL"], new() { { "TypeScript", 62 }, { "Vue", 30 }, { "CSS", 8 } }, 90, false, other),
            P("Shopkit", "Готовый старт для интернет-магазина: каталог, корзина, заказы и панель управления.", 78000, "E-commerce", "MVP", "shop", ["Next.js", "Stripe", "Supabase"], new() { { "TypeScript", 81 }, { "CSS", 15 }, { "SQL", 4 } }, 84, false, other),
            P("Commitly", "Telegram-бот, который превращает активность на GitHub в привычку. Стрики и статистика.", 18000, "Боты", "Готовый продукт", "commit", ["Python", "aiogram", "Redis"], new() { { "Python", 94 }, { "HTML", 6 } }, 79),
            P("Pulse UI", "Библиотека интерфейсных компонентов: 40 элементов с тёмной темой и документацией.", 32000, "Библиотеки", "Готовый продукт", "pulse", ["React", "Storybook", "Tailwind CSS"], new() { { "TypeScript", 72 }, { "CSS", 28 } }, 91, false, other),
            P("Wander", "Мобильный планировщик путешествий. Маршруты, места и совместное планирование.", 54000, "Мобильные приложения", "Прототип", "wander", ["React Native", "Expo", "Supabase"], new() { { "TypeScript", 88 }, { "JavaScript", 12 } }, 76)
        };
        for (int i = 0; i < projects.Length; i++)
        {
            projects[i].CreatedAt = DateTime.UtcNow.AddDays(-i - 1);
            projects[i].Views = 370 - i * 31;
            projects[i].CodeUpdatedAt = DateTime.UtcNow.AddDays(-i * 7 - 3);
        }

        db.Projects.AddRange(projects);
        var draft = P("DevNotes", "Рабочее пространство для заметок разработчика с поддержкой Markdown и быстрым поиском.", 27000, "Инструменты", "Прототип", "commit", ["React", ".NET"], new() { { "TypeScript", 60 }, { "C#", 40 } }, 80);
        draft.Review = "pending";
        draft.Featured = false;
        db.Projects.Add(draft);
        db.Favorites.Add(new() { UserId = buyer.Id, ProjectId = projects[0].Id });
        var context = new Conversation
        {
            BuyerId = buyer.Id,
            SellerId = seller.Id,
            ProjectId = projects[0].Id,
            Subject = projects[0].Title
        };
        db.Conversations.Add(context);
        db.Messages.AddRange(new Message { ConversationId = context.Id, SenderId = buyer.Id, Text = "Здравствуйте! Интересен Orbit Analytics. Поможете с развёртыванием?", ReadAt = DateTime.UtcNow }, new Message { ConversationId = context.Id, SenderId = seller.Id, Text = "Привет! Конечно. Передам документацию и помогу с первым запуском. Задавайте вопросы 🙂" });
        db.Notify(seller.Id, "DevNotes отправлен на модерацию.");
        db.Audits.Add(new() { ProjectId = projects[0].Id, UserId = seller.Id, Status = "completed", CompletedAt = DateTime.UtcNow, ResultJson = DataJson.Encode(AuditReportFactory.CreateDemo(projects[0])) });
        await db.SaveChangesAsync();
    }
}
