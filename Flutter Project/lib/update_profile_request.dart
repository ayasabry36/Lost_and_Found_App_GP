class UpdateProfileRequest {
  final String? name;
  final String? phone;
  final String? newPassword;
  final String? confirmNewPassword;

  UpdateProfileRequest({
    this.name,
    this.phone,
    this.newPassword,
    this.confirmNewPassword,
  });

  Map<String, dynamic> toJson() {
    return {
      'name': name,
      'phone': phone,
      'newPassword': newPassword,
      'confirmNewPassword': confirmNewPassword,
    };
  }
}