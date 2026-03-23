using AN_FINAL_0020.Extensions;
using AN_FINAL_0020.Models;
using AN_FINAL_0020.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AN_FINAL_0020.Controllers
{
    [Authorize] // Yêu cầu đăng nhập để xài giỏ hàng
    public class ShoppingCartController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShoppingCartController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IProductRepository productRepository)
        {
            _context = context;
            _userManager = userManager;
            _productRepository = productRepository;
        }

        // HÀM XỬ LÝ: THÊM VÀO GIỎ & MUA NGAY
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity, string buttonType)
        {
            var product = await GetProductFromDatabase(productId);
            var cartItem = new CartItem
            {
                ProductId = productId,
                Name = product.Name,
                Price = product.Price,
                Quantity = quantity
            };

            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            cart.AddItem(cartItem);
            HttpContext.Session.SetObjectAsJson("Cart", cart);

            // Phân luồng điều hướng dựa vào nút bấm
            if (buttonType == "buy_now")
            {
                // Nhấn "Mua ngay" -> Tới trạm thanh toán
                return RedirectToAction("Index");
            }
            else
            {
                // Nhấn "Thêm vào giỏ" -> Ở lại trang hiện tại (Trang chủ)
                string referer = Request.Headers["Referer"].ToString();
                return Redirect(string.IsNullOrEmpty(referer) ? "/" : referer);
            }
        }

        // HÀM XỬ LÝ: HIỂN THỊ GIỎ HÀNG
        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            return View(cart);
        }

        // HÀM XỬ LÝ: LẤY SẢN PHẨM TỪ DB
        private async Task<Product> GetProductFromDatabase(int productId)
        {
            var product = await _productRepository.GetByIdAsync(productId);
            return product;
        }

        // HÀM XỬ LÝ: XÓA SẢN PHẨM KHỎI GIỎ
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart is not null)
            {
                cart.RemoveItem(productId);
                HttpContext.Session.SetObjectAsJson("Cart", cart);
            }
            return RedirectToAction("Index");
        }

        // ==========================================
        // CÁC HÀM XỬ LÝ THANH TOÁN (CHECKOUT)
        // ==========================================

        public IActionResult Checkout()
        {
            return View(new Order());
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(Order order)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart == null || !cart.Items.Any())
            {
                return RedirectToAction("Index");
            }

            var user = await _userManager.GetUserAsync(User);
            order.UserId = user.Id;
            order.OrderDate = DateTime.UtcNow;
            order.TotalPrice = cart.Items.Sum(i => i.Price * i.Quantity);

            order.OrderDetails = cart.Items.Select(i => new OrderDetail
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                Price = i.Price
            }).ToList();

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Cart");

            return View("OrderCompleted", order.Id);
        }
    }
}