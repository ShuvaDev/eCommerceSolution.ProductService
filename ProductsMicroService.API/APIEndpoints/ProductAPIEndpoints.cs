using BusinessLogicLayer.DTO;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Validators;
using FluentValidation;
using FluentValidation.Results;

namespace ProductsMicroService.API.APIEndpoints
{
    public static class ProductAPIEndpoints
    {
        public static IEndpointRouteBuilder MapProductAPIEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("/api/products", async (IProductsService productsService) =>
            {
                List<ProductResponse> products = await productsService.GetProducts();
                return Results.Ok(products);
            });

            app.MapGet("/api/products/search/product-id/{ProductId:guid}", async (IProductsService productsService, Guid ProductId) =>
            {
                ProductResponse? product = await productsService.GetProductByCondition(temp => temp.ProductId == ProductId); ;
                return Results.Ok(product);
            });

            app.MapGet("/api/products/search/{SearchString}", async (IProductsService productsService, string SearchString) =>
            {
                List<ProductResponse?> productsByProductName = await productsService.GetProductsByCondition(temp => temp.ProductName != null && temp.ProductName.ToLower().Contains(SearchString.ToLower()));

                List<ProductResponse?> productsByCategory = await productsService.GetProductsByCondition(temp => temp.Category != null && temp.Category.ToLower().Contains(SearchString.ToLower()));

                var products = productsByProductName.Union(productsByCategory);

                return Results.Ok(products);
            });

            app.MapPost("/api/products", async (IProductsService productsService, 
                IValidator<ProductAddRequest> productAddRequestValidator, 
                ProductAddRequest productAddRequest) =>
            {
                ValidationResult validationResult = await productAddRequestValidator.ValidateAsync(productAddRequest);

                if (!validationResult.IsValid)
                {
                    Dictionary<string, string[]> errors = validationResult.Errors
                        .GroupBy(temp => temp.PropertyName)
                        .ToDictionary(grp => grp.Key, grp => grp.Select(err => err.ErrorMessage).ToArray());

                    return Results.ValidationProblem(errors);
                }
                
                var addedProductResponse = await productsService.AddProduct(productAddRequest);

                if (addedProductResponse != null)
                    return Results.Created($"/api/products/search/product-id/{addedProductResponse.ProductID}", addedProductResponse);

                return Results.Problem("Error in adding product");
            });

            app.MapPut("/api/products", async (IProductsService productsService,
                IValidator<ProductUpdateRequest> productUpdateRequestValidator,
                ProductUpdateRequest productUpdateRequest) =>
            {
                ValidationResult validationResult = await productUpdateRequestValidator.ValidateAsync(productUpdateRequest);

                if (!validationResult.IsValid)
                {
                    Dictionary<string, string[]> errors = validationResult.Errors
                        .GroupBy(temp => temp.PropertyName)
                        .ToDictionary(grp => grp.Key, grp => grp.Select(err => err.ErrorMessage).ToArray());

                    return Results.ValidationProblem(errors);
                }

                var updatedProductResponse = await productsService.UpdateProduct(productUpdateRequest);

                if (updatedProductResponse != null)
                    return Results.Ok(updatedProductResponse);

                return Results.Problem("Error in updating product");
            });

            app.MapDelete("/api/products/{ProductId:guid}", async (IProductsService productsService,
                Guid ProductId) =>
            {
                bool isDeleted = await productsService.DeleteProduct(ProductId);

                if (isDeleted)
                    return Results.Ok(true);

                return Results.Problem("Error in deleting product");
            });
            
            return app;
        }
    }
}
