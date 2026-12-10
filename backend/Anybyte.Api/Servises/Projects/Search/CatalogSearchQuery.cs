using Anybyte.Models;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;

public static class CatalogSearchQuery
{
    public static IQueryable<Project> Apply(IQueryable<Project> query, string[] words, bool postgres, bool fuzzy = false)
    {
        if (words.Length == 0) return query.Where(_ => false);
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            var stem = SearchNormalizer.Stem(word);
            var whole = " " + stem + " ";
            var prefix = " " + word;
            var complete = i == words.Length - 1 && word.Length >= 3;
            var typo = fuzzy && word.Length is >= 4 and <= 64;
            if (postgres)
                query = query.Where(p => EF.Functions.ToTsVector("simple", p.SearchLexemes).Matches(EF.Functions.PlainToTsQuery("simple", stem))
                    || (complete && (p.SearchTitle.StartsWith(word) || p.SearchTitle.Contains(prefix)
                        || p.SearchTechnologies.StartsWith(word) || p.SearchTechnologies.Contains(prefix)))
                    || (typo && ((EF.Functions.TrigramsAreWordSimilar(word, p.SearchTitle) && SearchTypoMatcher.Matches(word, p.SearchTitle))
                        || (EF.Functions.TrigramsAreWordSimilar(word, p.SearchTechnologies) && SearchTypoMatcher.Matches(word, p.SearchTechnologies)))));
            else
                query = query.Where(p => p.SearchLexemes.Contains(whole)
                    || (complete && (p.SearchTitle.StartsWith(word) || p.SearchTitle.Contains(prefix)
                        || p.SearchTechnologies.StartsWith(word) || p.SearchTechnologies.Contains(prefix)))
                    || (typo && (SearchTypoMatcher.Matches(word, p.SearchTitle) || SearchTypoMatcher.Matches(word, p.SearchTechnologies))));
        }
        return query;
    }

    public static Expression<Func<Project, int>> Relevance(string normalized, string[] words)
    {
        // Exact title always outranks accumulated field matches (queries are limited to 12 words).
        Expression<Func<Project, int>> score = p => p.SearchTitle == normalized ? 10000 : 0;
        foreach (var word in words)
        {
            var whole = " " + SearchNormalizer.Stem(word) + " ";
            Expression<Func<Project, int>> fieldScore = p => (p.SearchTitleLexemes.Contains(whole) ? 100 : 0)
                + (p.SearchTechnologyLexemes.Contains(whole) ? 70 : 0) + (p.SearchSummaryLexemes.Contains(whole) ? 30 : 0);
            var body = new ReplaceParameter(fieldScore.Parameters[0], score.Parameters[0]).Visit(fieldScore.Body)!;
            score = Expression.Lambda<Func<Project, int>>(Expression.Add(score.Body, body), score.Parameters);
        }
        return score;
    }

    private sealed class ReplaceParameter(ParameterExpression source, ParameterExpression target) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == source ? target : node;
    }
}
