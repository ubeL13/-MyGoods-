using MyGoods.Core.Entities;

namespace MyGoods.Application.Helpers;

/// <summary>
/// Работа с деревом категорий.
/// </summary>
public static class CategoryTreeHelper
{
    /// <summary>
    /// Возвращает идентификаторы категории и всех её подкатегорий на любой глубине.
    /// Категорий немного, поэтому дерево обходится в памяти по уже загруженному списку.
    /// </summary>
    /// <param name="categories">Все категории</param>
    /// <param name="categoryId">Идентификатор выбранной категории</param>
    public static List<Guid> WithDescendants(IReadOnlyCollection<Category> categories, Guid categoryId)
    {
        var result = new List<Guid> { categoryId };

        // Обход в ширину: берём детей уже найденных категорий, пока новые не закончатся
        for (var i = 0; i < result.Count; i++)
        {
            var parentId = result[i];
            result.AddRange(categories.Where(c => c.ParentId == parentId).Select(c => c.Id));
        }

        return result;
    }
}
