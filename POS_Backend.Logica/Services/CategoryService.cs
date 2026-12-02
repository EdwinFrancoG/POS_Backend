using POS_Backend.Logica.Domain;
using System;
using System.Collections.Generic;
using System.Text;

namespace POS_Backend.Logica.Services
{
    public class CategoryService
    {
        private readonly CategoryDomain _categoryDomain;

        public CategoryService(CategoryDomain categoryDomain)
        {
            _categoryDomain = categoryDomain;
        }

        public async Task<IEnumerable<Category>> GetCategories()
        {
            var response = await _categoryDomain.GetCategories();
            return response;
        }


        // Devuelve "OK" si se creó, o el mensaje de validación si no.
        // Los errores inesperados (base de datos, etc.) los atiende GlobalExceptionHandler.
        public async Task<string> insertCategory(Category category)
        {
            // El Id lo genera la base de datos (identity); se ignora el que venga del cliente.
            category.Id = 0;

            // CrearAsync valida, normaliza el nombre, revisa duplicados, activa la categoría y guarda.
            var resultado = await _categoryDomain.CrearAsync(category);

            return resultado.Exito ? "OK" : resultado.Error ?? "No se pudo crear la categoría";
        }
    }
}
