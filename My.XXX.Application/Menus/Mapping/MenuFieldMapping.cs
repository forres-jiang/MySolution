using My.XXX.Domain.Menus.Models;
using System;
using System.Collections.Generic;

namespace My.XXX.Application.Menus.Mapping;

internal static class MenuFieldMapping
{
    private static readonly IReadOnlyDictionary<string, MenuOptionalField> Fields = CreateFields();

    private static IReadOnlyDictionary<string, MenuOptionalField> CreateFields()
    {
        return new Dictionary<string, MenuOptionalField>(StringComparer.OrdinalIgnoreCase)
        {
            ["Description"] = MenuOptionalField.Description,
            ["Icon"] = MenuOptionalField.Icon,
            ["Url"] = MenuOptionalField.Address,
            ["Component"] = MenuOptionalField.View,
            ["ControllerName"] = MenuOptionalField.Resource,
            ["ActionName"] = MenuOptionalField.Operation,
            ["LinkTarget"] = MenuOptionalField.OpenMode
        };
    }

    public static List<MenuOptionalField>? ToDomain(List<string>? fields)
    {
        if (fields == null)
        {
            return null;
        }

        var result = new List<MenuOptionalField>(fields.Count);

        foreach (var field in fields)
        {
            if (field == null || !Fields.TryGetValue(field, out var value))
            {
                value = (MenuOptionalField)(-1);
            }

            result.Add(value);
        }

        return result;
    }
}