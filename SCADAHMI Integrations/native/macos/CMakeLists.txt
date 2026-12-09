cmake_minimum_required(VERSION 3.20)

project(SCADAHMI_macOS LANGUAGES CXX OBJCXX)

add_library(SCADAHMI_macOS SHARED
    MediaRemote.mm
)

set_target_properties(SCADAHMI_macOS PROPERTIES
    OUTPUT_NAME "SCADAHMI_macOS"
    CXX_STANDARD 17
    CXX_STANDARD_REQUIRED ON
    OBJCXX_STANDARD 17
    OBJCXX_STANDARD_REQUIRED ON
)

# MediaRemote itself is not linked: it is a private framework and is loaded
# with dlopen at runtime (see MediaRemote.mm).
target_compile_options(SCADAHMI_macOS PRIVATE -fobjc-arc -fvisibility=hidden)

target_link_libraries(SCADAHMI_macOS PRIVATE
    "-framework Foundation"
)
