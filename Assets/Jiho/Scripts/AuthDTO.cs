//서버에서 전달되는 JSON 응답을 객체화하기 위해 데이터 구조체를 생성

using System;

[Serializable]
public class UserData
{
    public string user_id;
    public string username;
    public string nickname;
    public string real_name;
    public string phone_number;
}

[Serializable]
public class RegisterRequest
{
    public string username;
    public string password;
    public string nickname;
    public string real_name;
    public string phone_number;
}

[Serializable]
public class LoginRequest
{
    public string username;
    public string password;
}

[Serializable]
public class AuthResponse
{
    public bool success;
    public string message;
    public string token;
    public UserData user;
}


// [아이디 찾기] 요청 DTO
[Serializable]
public class FindIdRequest
{
    public string real_name;
    public string phone_number;
}

// [아이디 찾기] 응답 DTO
[Serializable]
public class FindIdResponse
{
    public bool success;
    public string message;
    public string username;
}

// [비밀번호 재설정] 요청 DTO
[Serializable]
public class ResetPasswordRequest
{
    public string username;
    public string real_name;
    public string phone_number;
    public string new_password;
}

// [비밀번호 재설정] 응답 DTO
[Serializable]
public class ResetPasswordResponse
{
    public bool success;
    public string message;
}