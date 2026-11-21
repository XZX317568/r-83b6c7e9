#import <UIKit/UIKit.h>
#import "UnityAppController.h"
extern "C" UIView* UnityGetGLView();

extern "C" float PortViewWidthInPoints()
{
    UIView *view = UnityGetGLView();
    return view ? (float)view.bounds.size.width : 0.0f;
}

extern "C" bool PortIsPhoneIdiom()
{
    return [[UIDevice currentDevice] userInterfaceIdiom] == UIUserInterfaceIdiomPhone;
}
