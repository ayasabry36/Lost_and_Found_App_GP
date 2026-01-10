import 'dart:io';

class RegisterRequest {
  final String name;
  final String email;
  final String phone;
  final String password;
  final File? profilePicture; // optional image

  RegisterRequest({
    required this.name,
    required this.email,
    required this.phone,
    required this.password,
      this.profilePicture 
  });

  Map<String, dynamic> toJson() => {
    'name': name,
    'email': email,
    'phone': phone,
    'password': password,
    'profilePicture':profilePicture,
  };
}

