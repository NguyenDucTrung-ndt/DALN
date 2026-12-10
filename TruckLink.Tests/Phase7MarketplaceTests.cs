using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase7MarketplaceTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase7MarketplaceTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task MarketplaceRedirectsToTrips_And_DispatchServiceEnforcesVehicleAndLicenseCompatibility()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "p7_shp");
        var (drvB2, drvB2Client) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p7_b2", "B2");
        var (drvC, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p7_c", "C");
        var (drvFc, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p7_fc", "FC");

        // 1. /Driver/Marketplace chuyển hướng về /Driver/Trips theo mô hình đội xe công ty
        var mkResp = await drvB2Client.GetAsync("/Driver/Marketplace");
        Assert.Equal(HttpStatusCode.Redirect, mkResp.StatusCode);
        Assert.Contains("/Driver/Trips", mkResp.Headers.Location?.ToString() ?? string.Empty);

        int shipmentHeavyId;
        int shipmentContainerId;
        int truck8TReadyId;
        int truck8TMaintId;
        int truckCont40Id;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

            var vReady = new Vehicle
            {
                DriverId = drvC.Id,
                LicensePlate = $"29C{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 2,
                PayloadCapacityTons = 8.0m,
                HomeDepot = "Hà Nội",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            var vMaint = new Vehicle
            {
                DriverId = null,
                LicensePlate = $"29M{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 2,
                PayloadCapacityTons = 8.0m,
                HomeDepot = "Hà Nội",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Maintenance,
                IsAvailable = false
            };
            var vCont = new Vehicle
            {
                DriverId = drvFc.Id,
                LicensePlate = $"15C{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 3,
                BodyTypeId = 8,
                PayloadCapacityTons = 30.0m,
                ContainerSizeFeet = 40,
                HomeDepot = "Hải Phòng",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.AddRange(vReady, vMaint, vCont);

            var sHeavy = new Shipment
            {
                ShipmentCode = $"TL-P7H-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Máy CNC 8 tấn",
                CargoType = "Máy móc thiết bị",
                WeightTons = 7.5m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Đông Anh",
                DeliveryProvince = "Đà Nẵng",
                DeliveryAddress = "Liên Chiểu",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 14000000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, RequiredBodyTypeId = 2, MinPayloadTons = 8.0m }
            };
            var sCont = new Shipment
            {
                ShipmentCode = $"TL-P7C-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Container 40ft xuất khẩu",
                CargoType = "Hóa chất",
                WeightTons = 25m,
                PickupProvince = "Hải Phòng",
                PickupAddress = "Cảng Tân Vũ",
                DeliveryProvince = "Hà Nội",
                DeliveryAddress = "KCN Thăng Long",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 8500000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 3, MinPayloadTons = 20m, RequiredContainerSizeFeet = 40 }
            };

            db.Shipments.AddRange(sHeavy, sCont);
            await db.SaveChangesAsync();

            shipmentHeavyId = sHeavy.Id;
            shipmentContainerId = sCont.Id;
            truck8TReadyId = vReady.Id;
            truck8TMaintId = vMaint.Id;
            truckCont40Id = vCont.Id;
        }

        // 2. DispatchService lọc xe bảo trì, lọc tài xế hạng B2 cho đơn 8T và yêu cầu FC cho Container 40ft
        using var checkScope = _factory.Services.CreateScope();
        var dispatchService = checkScope.ServiceProvider.GetRequiredService<IDispatchService>();

        var heavyCands = await dispatchService.GetEligibleCandidatesAsync(shipmentHeavyId);
        Assert.True(heavyCands.Vehicles.First(v => v.Vehicle.Id == truck8TReadyId).IsEligible);
        Assert.False(heavyCands.Vehicles.First(v => v.Vehicle.Id == truck8TMaintId).IsEligible);
        Assert.False(heavyCands.Drivers.First(d => d.Driver.Id == drvB2.Id).IsEligible);
        Assert.True(heavyCands.Drivers.First(d => d.Driver.Id == drvC.Id).IsEligible);

        var contCands = await dispatchService.GetEligibleCandidatesAsync(shipmentContainerId);
        Assert.True(contCands.Vehicles.First(v => v.Vehicle.Id == truckCont40Id).IsEligible);
        Assert.False(contCands.Drivers.First(d => d.Driver.Id == drvC.Id).IsEligible);
        Assert.True(contCands.Drivers.First(d => d.Driver.Id == drvFc.Id).IsEligible);
    }
}
