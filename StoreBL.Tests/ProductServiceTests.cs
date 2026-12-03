using Moq;
using NUnit.Framework;
using StoreBL.Exceptions;
using StoreBL.Products;
using StoreBL.Users;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreBL.Tests
{
    [TestFixture]
    public class ProductServiceTests
    {
        private Mock<IProductDAL> _productDal = null!;
        private Mock<ICategoryDAL> _categoryDal = null!;
        private Mock<IPriceHistoryDAL> _historyDal = null!;
        private Mock<IUserSession> _session = null!;
        private ProductService _service = null!;

        [SetUp]
        public void SetUp()
        {
            _productDal = new Mock<IProductDAL>();
            _categoryDal = new Mock<ICategoryDAL>();
            _historyDal = new Mock<IPriceHistoryDAL>();
            _session = new Mock<IUserSession>();

            _session.Setup(s => s.IsProductManager).Returns(true);

            _categoryDal.Setup(d => d.GetById(1)).Returns(new CategoryDTO { CategoryId = 1, CategoryName = "Toys" });
            _categoryDal.Setup(d => d.GetById(2)).Returns(new CategoryDTO { CategoryId = 2, CategoryName = "Old", IsDeleted = true });
            _categoryDal.Setup(d => d.GetById(3)).Returns(new CategoryDTO { CategoryId = 3, CategoryName = "Games" });

            _productDal.Setup(d => d.GetAll()).Returns(() => new List<ProductDTO>
            {
                new ProductDTO { ProductId = 10, ProductName = "Lego", CategoryId = 1, PurchasePrice = 100, SellingPrice = 150 },
                new ProductDTO { ProductId = 11, ProductName = "Doll", CategoryId = 1, PurchasePrice = 50,  SellingPrice = 80 },
                new ProductDTO { ProductId = 20, ProductName = "Ball", CategoryId = 2, PurchasePrice = 10,  SellingPrice = 20, IsBlocked = true }
            });
            _productDal.Setup(d => d.GetById(10)).Returns(() =>
                new ProductDTO { ProductId = 10, ProductName = "Lego", CategoryId = 1, PurchasePrice = 100, SellingPrice = 150 });
            _productDal.Setup(d => d.GetById(20)).Returns(() =>
                new ProductDTO { ProductId = 20, ProductName = "Ball", CategoryId = 2, PurchasePrice = 10, SellingPrice = 20, IsBlocked = true });

            _productDal.Setup(d => d.Create(It.IsAny<ProductDTO>())).Returns<ProductDTO>(p => p);
            _productDal.Setup(d => d.Update(It.IsAny<ProductDTO>())).Returns(true);

            _service = new ProductService(_productDal.Object, _categoryDal.Object, _historyDal.Object, _session.Object);
        }

        [Test]
        public void Create_ValidProduct_TrimsNameAndDoesNotChangeInput()
        {
            ProductDTO? saved = null;
            _productDal.Setup(d => d.Create(It.IsAny<ProductDTO>()))
                .Callback<ProductDTO>(p => saved = p)
                .Returns<ProductDTO>(p => p);
            var input = new ProductDTO { ProductName = "  Puzzle  ", CategoryId = 1, PurchasePrice = 30, SellingPrice = 45 };

            _service.Create(input);

            Assert.That(saved!.ProductName, Is.EqualTo("Puzzle"));
            Assert.That(input.ProductName, Is.EqualTo("  Puzzle  "));
        }

        [Test]
        public void Create_SameNameInSameCategory_Throws()
        {
            var product = new ProductDTO { ProductName = "lego", CategoryId = 1, PurchasePrice = 1, SellingPrice = 2 };

            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(product));

            Assert.That(ex!.Message, Does.Contain("вже є в цій категорії"));
        }


        [Test]
        public void Delete_NotBlockedProduct_ThrowsAndDoesNotCallDal()
        {
            Assert.Throws<BusinessRuleException>(() => _service.Delete(10));   

            _productDal.Verify(d => d.Delete(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void Delete_BlockedProduct_DeletesHistoryAndProduct()
        {
            _historyDal.Setup(d => d.GetAll()).Returns(new List<PriceHistoryDTO>
            {
                new PriceHistoryDTO { PriceHistoryId = 5, ProductId = 20 },
                new PriceHistoryDTO { PriceHistoryId = 6, ProductId = 10 } 
            });

            _service.Delete(20);  

            _historyDal.Verify(d => d.Delete(5), Times.Once);
            _historyDal.Verify(d => d.Delete(6), Times.Never);
            _productDal.Verify(d => d.Delete(20), Times.Once);
        }

        // ----- Асинхронні версії -----

        private void SetupAsync()
        {
            _productDal.Setup(d => d.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _productDal.Object.GetAll());
            _productDal.Setup(d => d.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int id, CancellationToken _) => _productDal.Object.GetById(id));
            _categoryDal.Setup(d => d.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int id, CancellationToken _) => _categoryDal.Object.GetById(id));
            _productDal.Setup(d => d.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProductDTO p, CancellationToken _) => p);
            _productDal.Setup(d => d.UpdateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _historyDal.Setup(d => d.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() =>
            [
                new PriceHistoryDTO { PriceHistoryId = 5, ProductId = 20, RowInsertTime = new DateTime(2026, 1, 1) },
                new PriceHistoryDTO { PriceHistoryId = 6, ProductId = 10 },
                new PriceHistoryDTO { PriceHistoryId = 7, ProductId = 20, RowInsertTime = new DateTime(2026, 2, 1) }
            ]);
        }

        [Test]
        public async Task GetByIdAsync_ReturnsProductFromDalAndPassesToken()
        {
            SetupAsync();
            using var source = new CancellationTokenSource();

            var product = await _service.GetByIdAsync(10, source.Token);

            Assert.That(product!.ProductName, Is.EqualTo("Lego"));
            _productDal.Verify(d => d.GetByIdAsync(10, source.Token), Times.Once);
        }

        [Test]
        public async Task GetByIdAsync_Missing_ReturnsNull()
        {
            SetupAsync();

            Assert.That(await _service.GetByIdAsync(999), Is.Null);
        }

        [Test]
        public async Task SearchAsync_TextAndCategory_FiltersAndSortsByName()
        {
            SetupAsync();

            var all = await _service.SearchAsync(null, 1);
            var found = await _service.SearchAsync(" LEG ", null);

            Assert.That(all.Select(p => p.ProductName), Is.EqualTo(new[] { "Doll", "Lego" }));
            Assert.That(found.Single().ProductId, Is.EqualTo(10));
        }

        [TestCase("lego", 1, "вже є в цій категорії")]
        [TestCase("Car", 2, "позначено на видалення")]
        [TestCase("Car", 99, "існуючу категорію")]
        [TestCase("  ", 1, "обов'язкова")]
        public void CreateAsync_Invalid_ThrowsAndDoesNotCallDal(string name, int categoryId, string message)
        {
            SetupAsync();

            var ex = Assert.ThrowsAsync<BusinessRuleException>(
                () => _service.CreateAsync(new ProductDTO { ProductName = name, CategoryId = categoryId }));

            Assert.That(ex!.Message, Does.Contain(message));
            _productDal.Verify(d => d.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestCase(120, 1)]
        [TestCase(100, 0)]
        public async Task UpdateAsync_WritesHistoryOnlyWhenPriceChanged(int purchasePrice, int expectedRecords)
        {
            SetupAsync();
            var product = new ProductDTO { ProductId = 10, ProductName = "Lego", CategoryId = 1, PurchasePrice = purchasePrice, SellingPrice = 150 };

            Assert.That(await _service.UpdateAsync(product), Is.True);

            _historyDal.Verify(d => d.CreateAsync(
                It.Is<PriceHistoryDTO>(h => h.OldPurchasePrice == 100 && h.NewPurchasePrice == purchasePrice),
                It.IsAny<CancellationToken>()), Times.Exactly(expectedRecords));
        }

        [Test]
        public async Task BlockAsync_ExistingProduct_SavesBlocked()
        {
            SetupAsync();

            await _service.BlockAsync(10);

            _productDal.Verify(d => d.UpdateAsync(It.Is<ProductDTO>(p => p.ProductId == 10 && p.IsBlocked), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void UnblockAsync_CategoryMarkedDeleted_Throws()
        {
            SetupAsync();

            Assert.ThrowsAsync<BusinessRuleException>(() => _service.UnblockAsync(20));
            _productDal.Verify(d => d.UpdateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task DeleteAsync_BlockedProduct_DeletesHistoryAndProduct()
        {
            SetupAsync();

            await _service.DeleteAsync(20);

            _historyDal.Verify(d => d.DeleteAsync(5, It.IsAny<CancellationToken>()), Times.Once);
            _historyDal.Verify(d => d.DeleteAsync(6, It.IsAny<CancellationToken>()), Times.Never);
            _productDal.Verify(d => d.DeleteAsync(20, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void DeleteAsync_NotBlockedProduct_Throws()
        {
            SetupAsync();

            Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(10));
        }

        [Test]
        public async Task GetPriceHistoryAsync_ReturnsOnlyThisProductNewestFirst()
        {
            SetupAsync();

            var history = await _service.GetPriceHistoryAsync(20);

            Assert.That(history.Select(h => h.PriceHistoryId), Is.EqualTo(new[] { 7, 5 }));
        }

        [TestCase(" LEGO ", 0, 1, true)]
        [TestCase("Lego", 10, 1, false)]
        [TestCase("Lego", 0, 3, false)]
        public async Task IsDuplicateAsync_ChecksNameWithinCategory(string name, int id, int categoryId, bool expected)
        {
            SetupAsync();

            var product = new ProductDTO { ProductId = id, ProductName = name, CategoryId = categoryId };

            Assert.That(await _service.IsDuplicateAsync(product), Is.EqualTo(expected));
        }

        [Test]
        public void SearchAsync_NotProductManager_Throws()
        {
            _session.Setup(s => s.IsProductManager).Returns(false);

            Assert.ThrowsAsync<BusinessRuleException>(() => _service.SearchAsync(null, null));
        }
    }
}
