using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Collections.Generic;
using System.Linq;
namespace ShippingManagementSystem.Web.Swagger.Filter
{
    public class TagDescriptionsDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            var tagsToUpdate = new List<OpenApiTag>
            {
                new OpenApiTag
                {
                    Name = "1. Account & Authentication",
                    Description = "Login, password reset and profile endpoints.\n" +
                                    "\n" +
                                    "Login, `ForgetPassword` and `ResetPassword` are public. `ChangePassword`, `GetSpecificUserData` and `EditProfile` need a token from any of the four roles.\n" +
                                    "\n" +
                                    "Send the token as `Authorization: Bearer {token}`."
                },
                new OpenApiTag
                {
                    Name = "2. Orders",
                    Description = "Create orders, follow them through their states and assign them to shipping representatives.\n" +
                                    "\n" +
                                    "An order starts as `New`. The shipping fee is calculated when the order is created (see `POST /Orders/CreateOrder`). An order has to be in the `Pendding` state before it can be assigned to a representative. Assigning sets it to `DeliveredToTheRepresentative`. The final state, for example `Delivered` or `PostPoned`, is set with `PUT /Orders/UpdateOrder/{id}`.\n" +
                                    "\n" +
                                    "Only orders in the `New` state can be deleted."
                },
                new OpenApiTag
                {
                    Name = "3. Merchants & Representatives",
                    Description = "Manage merchants and shipping representatives.\n" +
                                    "\n" +
                                    "Both are Identity users with an extra profile. A merchant has a store name, special pickup fee, assigned branches and optional special prices per city. A representative has a commission setting (`DiscountType` and `CompanyPercentage`) and a list of governorates they cover.\n" +
                                    "\n" +
                                    "Add and update run inside one database transaction, so a failed step rolls back everything. Delete is a toggle: it marks the user as deleted, and calling it again restores the user. These endpoints are for Admins, or Employees with the matching permission."
                },
                new OpenApiTag
                {
                    Name = "4. Setup & Pricing Data",
                    Description = "Reference data that orders depend on: governorates, cities, branches, charge types, rejection reasons and the global pricing settings.\n" +
                                    "\n" +
                                    "Governorates, cities, branches and charge types use soft delete. Rejection reasons are deleted for real.\n" +
                                    "\n" +
                                    "Changing a price here affects orders created afterwards. Orders that already exist keep the price they were created with. Reading is open to Admin, Merchant and Shipping Representative. Writing is for Admins, or Employees with the matching permission. The `RejectedReasons` endpoints currently have no authentication."
                },
                new OpenApiTag
                {
                    Name = "5. Staff, Groups & Dashboard",
                    Description = "Employees, permission groups and the dashboard.\n" +
                                    "\n" +
                                    "An employee belongs to one permission group and one or more branches. The group decides which permissions go into the employee's token.\n" +
                                    "\n" +
                                    "These endpoints are for Admins, or Employees with the matching permission. `GET /Dashboard` currently has no authentication."
                }
            };

            foreach (var tag in tagsToUpdate)
            {
                var existingTag = swaggerDoc.Tags.FirstOrDefault(t => t.Name == tag.Name);

                if (existingTag != null)
                    existingTag.Description = tag.Description;
                else
                    swaggerDoc.Tags.Add(tag);
            }
        }
    }

}
