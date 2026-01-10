import 'dart:async';
import 'package:flutter/material.dart';
import 'package:google_maps_flutter/google_maps_flutter.dart';
import 'package:location/location.dart' as loc;

class MapPage extends StatefulWidget {
  const MapPage({super.key});

  @override
  State<MapPage> createState() => _MapPageState();
}

class _MapPageState extends State<MapPage> {
  final Completer<GoogleMapController> _mapcontroller = Completer<GoogleMapController>();
  loc.Location _locationController = loc.Location();
  LatLng? _currentp;
  Set<Marker> _markers = {};

  @override
  void initState() {
    super.initState();
  Future.microtask(() => getLocationUpdates());
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text("Select Locations"),
        backgroundColor: Colors.blue,
      ),
      body: _currentp == null
          ? const Center(child: Text("Loading..."))
          : GoogleMap(
              onMapCreated: (GoogleMapController controller) {
                _mapcontroller.complete(controller);
              },
              initialCameraPosition: CameraPosition(target: _currentp!, zoom: 12),
              markers: _markers,
              onTap: _handleMapTap,
              myLocationEnabled: true, // ✅ تظهر موقعك الحالي كبقعة زرقاء
              myLocationButtonEnabled: true,
            ),
      floatingActionButton: _markers.isNotEmpty
          ? FloatingActionButton.extended(
              onPressed: () {
                List<Map<String, dynamic>> locations = _markers.map((m) => {
                      "latitude": m.position.latitude,
                      "longitude": m.position.longitude,
                    }).toList();
                Navigator.pop(context, locations);
              },
              label: const Text("Save Locations"),
              icon: const Icon(Icons.check),
            )
          : null,
    );
  }

  Future<void> _cameraToPosition(LatLng pos) async {
    final GoogleMapController controller = await _mapcontroller.future;
    CameraPosition _newcameraposition = CameraPosition(target: pos, zoom: 12);
    await controller.animateCamera(CameraUpdate.newCameraPosition(_newcameraposition));
  }

  Future<void> getLocationUpdates() async {
    bool _serviceEnabled = await _locationController.serviceEnabled();
    if (!_serviceEnabled) {
      _serviceEnabled = await _locationController.requestService();
      if (!_serviceEnabled) {
        _setDefaultLocation();
        return;
      }
    }

    var _permissionGranted = await _locationController.hasPermission();
    if (_permissionGranted == loc.PermissionStatus.denied) {
      _permissionGranted = await _locationController.requestPermission();
      if (_permissionGranted != loc.PermissionStatus.granted) {
        _setDefaultLocation();
        return;
      }
    }

    final currentLocation = await _locationController.getLocation();
    if (currentLocation.latitude != null && currentLocation.longitude != null) {
      setState(() {
        _currentp = LatLng(currentLocation.latitude!, currentLocation.longitude!);
        _cameraToPosition(_currentp!);
      });
    }
  }

  void _setDefaultLocation() {
    setState(() {
      _currentp = const LatLng(30.0444, 31.2357); // وسط القاهرة كمكان افتراضي
    });

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text("تم فتح الخريطة بدون تحديد الموقع الحالي"),
        duration: Duration(seconds: 3),
      ),
    );
  }

  void _handleMapTap(LatLng tappedPoint) {
    final markerId = MarkerId(DateTime.now().millisecondsSinceEpoch.toString());

    setState(() {
      _markers.add(Marker(
        markerId: markerId,
        position: tappedPoint,
        icon: BitmapDescriptor.defaultMarkerWithHue(BitmapDescriptor.hueRed),
      ));
    });
  }
}
