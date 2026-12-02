// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using System.Linq;

namespace CSharpUnityPlayground.LinqExtensions
{
    /// <summary>
    /// Extensiones puras sobre IEnumerable<T> construidas con LINQ.
    /// No modifican la colección original: devuelven una nueva secuencia con el cambio aplicado.
    ///
    /// ¿Cuándo usarlas?
    /// - Cuando querés mantener intacta una lista base (ej. rutas de patrulla, estados, candidatos)
    ///   mientras probás variantes o agregás/quitás elementos de forma temporal.
    /// - Cuando buscás claridad y evitar bugs por mutación compartida.
    ///
    /// ¿Cuándo NO abusar?
    /// - Dentro de Update() con miles de elementos cada frame si te preocupa la presión al GC.
    ///   En esos casos, usalo al cambiar de estado/evento o materializá solo cuando haga falta.
    /// </summary>
    public static class ImmutableLinqExtensions
    {
        /// <summary>
        /// Devuelve una nueva secuencia con 'item' agregado al final, sin alterar 'source'.
        /// Internamente usa Enumerable.Concat (ejecución diferida hasta que se itera).
        /// </summary>
        public static IEnumerable<T> AddImmutable<T>(this IEnumerable<T> source, T item)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source), "La secuencia origen no puede ser null.");

            // Envolvemos 'item' en un array de un elemento para concatenarlo con LINQ.
            return source.Concat(new[] { item });
        }

        /// <summary>
        /// Devuelve una nueva secuencia omitiendo las apariciones de 'item', sin alterar 'source'.
        /// Internamente usa Enumerable.Where para filtrar sin mutar la colección original.
        /// </summary>
        public static IEnumerable<T> RemoveImmutable<T>(
            this IEnumerable<T> source,
            T item,
            IEqualityComparer<T> comparer = null)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source), "La secuencia origen no puede ser null.");

            IEqualityComparer<T> activeComparer = comparer ?? EqualityComparer<T>.Default;

            // Mantenemos todo lo que NO sea igual a 'item' según el comparador.
            return source.Where(element => !activeComparer.Equals(element, item));
        }
    }
}