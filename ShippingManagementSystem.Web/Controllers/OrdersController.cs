using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.OrderDTOs;
using ShippingManagementSystem.Domain.DTOs.ProductDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.OrderSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.OrdersExamples.Requests;
using ShippingManagementSystem.Web.Swagger.OrdersExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.OrdersExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.Schemas;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class OrdersController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrdersController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        #region Get All Orders

        [HttpGet]
        [Route("~/Orders/GetAll")]
        [Authorize(Policy =
          $"Permission={Orders.View};" +
          $"RequiredRole={Roles.Employee};" +
          $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetOrdersList",
            Summary = "List orders",
            Description = "Returns a paginated list of orders. Every filter is optional:\n" +
                          "\n" +
                          "- `Search`: matches the customer name and both phone numbers.\n" +
                          "- `OrderState`, `OrderType`, `PaymentType`: filter by those values.\n" +
                          "- `CityId`, `BranchId`, `MerchantId`, `ShippingRepresentativeId`: filter by those ids.\n" +
                          "- `FromDate` and `ToDate`: filter by creation date.\n" +
                          "- `IsDeleted`: show soft-deleted orders.\n" +
                          "- `Sort`, `PageIndex`, `PageSize`: sorting and paging.\n" +
                          "\n" +
                          "The list is not filtered by the caller. A merchant sees only their own orders if the client sends their `MerchantId`.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerRequestExample(typeof(OrderParams), typeof(OrderParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllOrdersSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<OrderDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllOrders([FromQuery] OrderParams param)
        {
            try
            {
                var result = await _unitOfWork.OrderService.GetAllOrdersAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        #endregion

        #region Get Order By Id

        [HttpGet]
        [Route("~/Orders/GetById/{id}")]
        [Authorize(Policy =
          $"Permission={Orders.View};" +
          $"RequiredRole={Roles.Employee};" +
          $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetOrderDetails",
            Summary = "Get an order by id",
            Description = "Returns one order: customer details, prices (`OrderPrice`, `ChargePrice`, `AmountReceived`), the city, branch, charge type, merchant, representative name and the list of products with weight and quantity.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: order not found.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetOrderByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(OrderNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _unitOfWork.OrderService.GetOrderByIdAsync(id);
            if (order == null)
                return NotFound($"Order with ID {id} not found");
            
            return Ok(order);
        }

        #endregion

        #region Assign Order To Delivery

        [HttpPut]
        [Route("~/Orders/AssignToDelivery/{id}")]
        [Authorize(Policy =
        $"Permission={Orders.Edit};" +
        $"RequiredRole={Roles.Employee};" +
        $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "AssignShipmentToDriver",
            Summary = "Assign an order to a representative",
            Description = "Gives an order to a shipping representative. The request needs `shippingRepresentativeId`. On success the order state becomes `DeliveredToTheRepresentative`.\n" +
                          "\n" +
                          "The order must be in the `Pendding` state. The call fails if the order is still `New`, is deleted, is already assigned, or the representative does not exist.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Orders.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: any of the rules above is broken. The message says which one.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerRequestExample(typeof(AssignOrderToDelivaryDTO), typeof(AssignOrderRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(AssignOrderSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(AssignOrderBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AssignOrderToDelivery(int id, [FromBody] AssignOrderToDelivaryDTO statusDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _unitOfWork.OrderService.AssignOrderToDelivaryAsync(id, statusDTO);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result.Message);
        }

        #endregion

        #region Get Orders By Status

        [HttpGet]
        [Route("~/Orders/GetByStatus/{status}")]
        [Authorize(Policy =
      $"Permission={Orders.View};" +
      $"RequiredRole={Roles.Employee};" +
      $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetOrdersByWorkflowStatus",
            Summary = "List orders by state",
            Description = "Returns every order in one state as a plain list, without paging. Example states: `New`, `Pendding`, `DeliveredToTheRepresentative`, `Delivered`, `CanceledByCustomer`, `PostPoned`.\n" +
                          "\n" +
                          "For large result sets use `GET /Orders/GetAll` with `OrderState` and paging instead.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.View` permission.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetOrdersByStatusSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(InvalidStatusErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(List<OrderDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetOrdersByStatus(string status)
        {
            var orders = await _unitOfWork.OrderService.GetOrdersByStatusAsync(status);
            return Ok(orders);
        }

        #endregion

        #region Get Products By Order Id

        [HttpGet]
        [Route("~/Orders/GetProductsByOrderId/{orderId}")]
        [Authorize(Policy =
      $"Permission={Orders.View};" +
      $"RequiredRole={Roles.Employee};" +
      $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetShipmentInventory",
            Summary = "List the products of an order",
            Description = "Returns the products of one order, each with its name, weight and quantity. The order's total weight is the sum of weight times quantity over these products.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.View` permission.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetProductsByOrderSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(OrderProductsNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(List<ProductDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetProductsByOrderId(int orderId)
        {
            var products = await _unitOfWork.OrderService.GetAllProductsByOrderIdAsync(orderId);
            return Ok(products);
        }

        #endregion

        #region CreateOrder

        [HttpPost]
        [Route("~/Orders/CreateOrder")]
        [Authorize(Policy =
            $"Permission={Orders.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant}")]
        [SwaggerOperation(
            OperationId = "PostCreateOrder",
            Summary = "Create an order",
            Description = "Creates an order in the `New` state and calculates its shipping fee (`ChargePrice`). The city, branch, charge type and merchant must exist. `AmountReceived` is set from `PaymentType` and `OrderPrice`. The response is a text message with the new order id.\n" +
                          "\n" +
                          "**How the fee is calculated**\n" +
                          "\n" +
                          "1. Start with the merchant's special price for the destination city. If there is none, use the city's `ChargePrice`.\n" +
                          "2. If `ShippingToVillage` is true, add the village price from the global settings.\n" +
                          "3. If the total weight is above the standard weight, add the price per extra kg for the excess.\n" +
                          "4. If `OrderType` is `PickupFromTheMerchant`, add the pickup fee.\n" +
                          "5. Add the `ExtraPrice` of the chosen charge type.\n" +
                          "\n" +
                          "The total weight is the sum of weight times quantity over all products.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, or an Employee with the `Orders.View` permission. (The code checks `View` here, not `Create`.)\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body, or the city, branch, charge type or merchant was not found.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerRequestExample(typeof(CreateOrderDTO), typeof(CreateOrderRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(CreateOrderSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CreateOrderBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDTO orderDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            
            var result = await _unitOfWork.OrderService.CreateOrderAsync(orderDTO);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);
                
            return Ok(result.Message);
        }

        #endregion

        #region Update Order Status

        [HttpPut]
        [Route("~/Orders/UpdateOrder/{id}")]
        [Authorize(Policy =
              $"Permission={Orders.Edit};" +
              $"RequiredRole={Roles.Employee};" +
              $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "PutUpdateOrderStatus",
            Summary = "Update an order's state and notes",
            Description = "Changes the state of an order and, optionally, its notes. `orderState` must be a valid state name. If `notes` is sent, it replaces the current notes.\n" +
                          "\n" +
                          "Typical use: a merchant sets `CanceledByCustomer`, a representative sets `Delivered` or `PostPoned`, an employee corrects a state or adds a note. The API does not check which role is making which change.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: order not found, or the state name is not valid.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerRequestExample(typeof(UpdateOrderStatusDTO), typeof(UpdateOrderStatusRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(UpdateOrderStatusSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(UpdateOrderStatusBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusDTO statusDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            
            var result = await _unitOfWork.OrderService.UpdateOrderStatusAsync(id, statusDTO);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);
                
            return Ok(result.Message);
        }

        #endregion

        #region Delete Order
        [HttpDelete]
        [Route("~/Orders/DeleteOrder/{id}")]
        [Authorize(Policy =
            $"Permission={Orders.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "DeleteShipment",
            Summary = "Delete or restore an order",
            Description = "Soft delete. The `IsDeleted` flag is flipped, so calling it again restores the order.\n" +
                          "\n" +
                          "Only orders in the `New` state can be deleted.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Orders.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: order not found, or the order is not in the `New` state. Both cases return `404` with a message.",
            Tags = new[] { "2. Orders" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteOrderSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(DeleteOrderBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(DeleteOrderNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var result = await _unitOfWork.OrderService.DeleteOrderAsync(id);
            
            if (!result.IsSuccess)
                return NotFound(result.Message);
                
            return Ok(result.Message);
        }

        #endregion

        #region AddRange Orders

        //[HttpPost]
        //[Route("~/Orders/CreateManyOrder")]
        //[Authorize(Policy =
        //    $"Permission={Orders.View};" +
        //    $"RequiredRole={Roles.Employee};" +
        //    $"AllowedRole={Roles.Admin},{Roles.Merchant}")]
        //public async Task<IActionResult> CreateManyOrder([FromBody] List<CreateOrderDTO> orderDTOs)
        //{
        //    if (!ModelState.IsValid)
        //        return BadRequest(ModelState);

        //    var result = await _unitOfWork.OrderService.CreateOrdersAsync(orderDTOs);

        //    if (!result.IsSuccess)
        //        return BadRequest(result.Message);

        //    return Ok(result.Message);
        //}

        #endregion
    }
} 
