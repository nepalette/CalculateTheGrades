FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Устанавливаем workload для MAUI Android
RUN dotnet workload install maui-android --skip-manifest-update

# Устанавливаем Java JDK 21, инструменты распаковки/загрузки и Android SDK command-line tools
ENV JAVA_HOME=/usr/lib/jvm/java-21-openjdk-amd64
ENV ANDROID_HOME=/usr/lib/android-sdk
ENV ANDROID_SDK_ROOT=/usr/lib/android-sdk
ENV PATH="${PATH}:${JAVA_HOME}/bin:${ANDROID_HOME}/cmdline-tools/latest/bin:${ANDROID_HOME}/platform-tools"

RUN apt-get update && apt-get install -y --no-install-recommends \
    openjdk-21-jdk \
    unzip \
    curl \
    && mkdir -p ${ANDROID_HOME}/cmdline-tools \
    && curl -fsSL https://dl.google.com/android/repository/commandlinetools-linux-11076708_latest.zip -o /tmp/cmdline-tools.zip \
    && unzip -q /tmp/cmdline-tools.zip -d ${ANDROID_HOME}/cmdline-tools \
    && mv ${ANDROID_HOME}/cmdline-tools/cmdline-tools ${ANDROID_HOME}/cmdline-tools/latest \
    && rm /tmp/cmdline-tools.zip \
    && yes | sdkmanager --licenses > /dev/null \
    && sdkmanager "platform-tools" "platforms;android-37.0" "build-tools;37.0.0" \
    && rm -rf /var/lib/apt/lists/*

# Копируем исходники проекта и собираем Android-цель
COPY . .
RUN dotnet build StudyProgress.AndroidApp/StudyProgress.AndroidApp.csproj \
    -f net11.0-android \
    -p:AndroidSdkDirectory=${ANDROID_SDK_ROOT} \
    -p:AcceptAndroidSDKLicenses=True

RUN dotnet publish StudyProgress.AndroidApp/StudyProgress.AndroidApp.csproj \
    -f net11.0-android \
    -c Release \
    -p:AndroidPackageFormat=apk \
    -p:AndroidSdkDirectory=${ANDROID_SDK_ROOT} \
    -p:AcceptAndroidSDKLicenses=True \
    -p:PublishTrimmed=false \
    -p:AndroidLinkMode=None \
    -o /out