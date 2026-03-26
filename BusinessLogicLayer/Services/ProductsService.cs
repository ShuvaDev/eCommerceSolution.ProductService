using AutoMapper;
using BusinessLogicLayer.DTO;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.RepositoryContracts;
using eCommerce.ProductsService.BusinessLogicLayer.RabbitMQ;
using FluentValidation;
using FluentValidation.Results;
using System.Linq.Expressions;

namespace BusinessLogicLayer.Services
{
    public class ProductsService : IProductsService
    {
        private readonly IProductsRepository _productsRepository;
        private readonly IMapper _mapper;
        private readonly IValidator<ProductAddRequest> _productAddRequestValidator;
        private readonly IValidator<ProductUpdateRequest> _productUpdateRequestValidator;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;

        public ProductsService(IProductsRepository productsRepository, 
            IMapper mapper, 
            IValidator<ProductUpdateRequest> productUpdateRequestValidator, 
            IValidator<ProductAddRequest> productAddRequestValidator,
            IRabbitMQPublisher rabbitMQPublisher)
        {
            _productsRepository = productsRepository;
            _mapper = mapper;
            _productUpdateRequestValidator = productUpdateRequestValidator;
            _productAddRequestValidator = productAddRequestValidator;
            _rabbitMQPublisher = rabbitMQPublisher;
        }
        public async Task<ProductResponse?> AddProduct(ProductAddRequest productAddRequest)
        {
            if (productAddRequest is null)
                throw new ArgumentNullException(nameof(productAddRequest));

            ValidationResult validationResult = await _productAddRequestValidator.ValidateAsync(productAddRequest);
            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ", validationResult.Errors.Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            Product product = _mapper.Map<Product>(productAddRequest);
            Product? addedProduct = await _productsRepository.AddProduct(product);

            if(addedProduct is null)
                return null;

            ProductResponse addedProductResponse = _mapper.Map<ProductResponse>(addedProduct);
            return addedProductResponse;
        }

        public async Task<bool> DeleteProduct(Guid productID)
        {
            Product? existingProduct = await _productsRepository.GetProductByCondition(temp => temp.ProductID == productID);

            if (existingProduct is null)
                return false;

            bool isDeleted = await _productsRepository.DeleteProduct(productID);

            if(isDeleted)
            {
                ProductDeletionMessage message = new ProductDeletionMessage(existingProduct.ProductID, existingProduct.ProductName);

                string routingKey = "product.delete";
                _rabbitMQPublisher.Publish(routingKey, message);
            }

            return isDeleted;
        }

        public async Task<ProductResponse?> GetProductByCondition(Expression<Func<Product, bool>> conditionExpression)
        {
            Product? product = await _productsRepository.GetProductByCondition(conditionExpression);
            if (product == null)
                return null;

            ProductResponse productResponse = _mapper.Map<ProductResponse>(product); 
            return productResponse;
        }

        public async Task<List<ProductResponse?>> GetProducts()
        {
            IEnumerable<Product?> products = await _productsRepository.GetProducts();

            IEnumerable<ProductResponse?> productResponses = _mapper.Map<IEnumerable<ProductResponse>>(products); 
            return productResponses.ToList();
        }

        public async Task<List<ProductResponse?>> GetProductsByCondition(Expression<Func<Product, bool>> conditionExpression)
        {
            IEnumerable<Product?> products = await _productsRepository.GetProductsByCondition(conditionExpression);

            IEnumerable<ProductResponse?> productResponses = _mapper.Map<IEnumerable<ProductResponse>>(products);
            return productResponses.ToList();
        }

        public async Task<ProductResponse?> UpdateProduct(ProductUpdateRequest productUpdateRequest)
        {
            Product? existingProduct = await _productsRepository.GetProductByCondition(temp => temp.ProductID == productUpdateRequest.ProductID);

            if (existingProduct is null)
                throw new ArgumentException("Invalid Product ID");

            ValidationResult validationResult = await _productUpdateRequestValidator.ValidateAsync(productUpdateRequest);

            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ", validationResult.Errors.Select(temp => temp.ErrorMessage)); //Error1, Error2, ...
                throw new ArgumentException(errors);
            }

            Product product = _mapper.Map<Product>(productUpdateRequest);

            //bool isProductNameChanged = productUpdateRequest.ProductName != existingProduct.ProductName;

            Product? updatedProduct = await _productsRepository.UpdateProduct(product);

            
            string routingKey = "product.update.name";
            // var message = new ProductNameUpdateMessage(product.ProductID, product.ProductName);
            _rabbitMQPublisher.Publish(routingKey, product);
            
             
            ProductResponse? updatedProductResponse = _mapper.Map<ProductResponse>(updatedProduct);

            return updatedProductResponse;
        }
    }
}
