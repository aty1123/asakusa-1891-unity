# S26에서 Unity판 APK 빌드하기

이 프로젝트에는 케이큐 1891편성 4량과 초기 1001편성 8량이 들어 있다. Unity 6000.0.56f1, URP 17.0.4, glTFast 6.10.0을 사용한다. 기본 차량은 1891이다. 정차 중 소리 설정 창 아래의 차량 변경 버튼으로 다른 편성의 새 운전을 시작한다.

## 1. 프로젝트를 개인 GitHub 저장소에 올리기

휴대폰의 Download 폴더에 Asakusa_1001F_Unity6_URP.zip을 저장한다. 같은 이름의 옛 ZIP이 있다면 이번에 받은 파일을 별도 폴더에 두고 아래 경로를 바꾼다. Termux에서 아래 명령을 한 줄씩 실행한다. 저장공간 권한은 한 번만 허용하면 된다.

```sh
termux-setup-storage
pkg install git gh unzip
unzip -n ~/storage/downloads/Asakusa_1001F_Unity6_URP.zip -d ~/keikyu-unity-120
bash ~/keikyu-unity-120/Asakusa1001Unity/phone-upload.sh
```

마지막 명령을 실행하면 GitHub 기기 로그인이 열리고 개인 계정에 비공개 asakusa-1891-unity 저장소를 만든다. 로그인이 브라우저로 열리지 않으면 Termux가 보여 준 github.com/login/device 주소를 휴대폰에서 열고 기기 코드를 입력한다. 이 과정은 직접 마지막 명령을 실행할 때 시작된다. 원본 RailSim 제작자와 부품 제작자는 RevisionCredits.txt에 기록돼 있다.

## 2. Unity가 해당 저장소를 읽도록 연결하기

1. Chrome에서 https://cloud.unity.com 을 열어 Unity ID로 로그인한다. 조직을 선택하고 프로젝트를 선택하거나 새로 만든다.
2. Development → Build Automation → Configurations → Get started로 들어간다. Source control에서 Manual setup → Git을 선택한다.
3. 스크립트 마지막에 출력된 git@github.com 주소를 입력한다. Unity가 표시한 SSH 공개키를 복사한다.
4. 스크립트가 출력한 GitHub 저장소의 Settings → Deploy keys에서 Add deploy key를 누른다. 이름을 Unity Build로 지정하고 공개키를 붙여 넣는다. 읽기 권한만으로 수동 빌드를 할 수 있다.
5. Unity 화면으로 돌아가 Save를 누른다.

## 3. Android APK 생성하기

Configurations에서 Android 대상을 추가한다. 브랜치는 main, Unity 버전은 Auto detect 또는 6000.0.56f1이다. 스크립트로 올리면 저장소 최상위에 Assets와 ProjectSettings가 있으므로 Project subfolder는 비워 둔다. 프로젝트의 시작 씬은 Assets/Asakusa.unity이다.

Android App Bundle 옵션이 보이면 해제하고 APK를 선택한다. 테스트 설치용 Credentials는 Auto-generated debug keystore를 선택한다. 설정을 저장한 다음 Build를 누른다. 실행 시간이 제공량을 넘는 경우의 조건은 Unity Dashboard에 표시된 DevOps 플랜에서 확인할 수 있다.

성공한 빌드의 Build history → ⋯ → Download .ZIP file을 누른 후 안의 APK를 열어 설치한다. Unity판의 패키지는 kr.aty.asakusa1001.unity다. 이 ZIP을 만드는 환경에서는 Unity Editor 클라우드 빌드를 실행하지 않았다.

## 공식 문서

- https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
- https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-android-application
- https://docs.unity.com/en-us/build-automation/check-build-results/overview
