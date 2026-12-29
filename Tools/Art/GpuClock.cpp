// QA-only timestamps for Unity's Windows D3D11 player. No interop on gameplay frames.
#include <d3d11.h>
#include <atomic>
#include "IUnityInterface.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsD3D11.h"
namespace {
    IUnityInterfaces* unity=nullptr;
    ID3D11DeviceContext* context=nullptr;
    struct Interval { ID3D11Query *scope=nullptr,*a=nullptr,*b=nullptr; bool waiting=false; };
    Interval ring[8];
    unsigned current=0;
    std::atomic<double> last{0};
    template<class T> void release(T*& p){if(p){p->Release();p=nullptr;}}
    void shutdown()
    {
        for(auto& s:ring){release(s.scope);release(s.a);release(s.b);s.waiting=false;}
        release(context);
    }
    bool prepare()
    {
        auto api=unity->Get<IUnityGraphicsD3D11>();
        if(!api)return false;
        auto d=api->GetDevice();
        if(!d)return false;
        d->GetImmediateContext(&context);
        for(auto& s:ring)
        {
            D3D11_QUERY_DESC clock={D3D11_QUERY_TIMESTAMP_DISJOINT,0};
            D3D11_QUERY_DESC time={D3D11_QUERY_TIMESTAMP,0};
            if(FAILED(d->CreateQuery(&clock,&s.scope))||FAILED(d->CreateQuery(&time,&s.a))||FAILED(d->CreateQuery(&time,&s.b)))
            {shutdown();return false;}
        }
        return true;
    }
    void UNITY_INTERFACE_API mark(int id)
    {
        if(!unity||(!context&&!prepare()))return;
        auto& s=ring[current];
        if(id==0)
        {
            if(s.waiting)
            {
                UINT64 a=0,b=0;
                D3D11_QUERY_DATA_TIMESTAMP_DISJOINT clock{};
                last=0;
                if(context->GetData(s.scope,&clock,sizeof(clock),0)==S_OK&&!clock.Disjoint&&clock.Frequency &&
                   context->GetData(s.a,&a,sizeof(a),0)==S_OK&&context->GetData(s.b,&b,sizeof(b),0)==S_OK&&b>a)
                    last=1000.0*(b-a)/clock.Frequency;
            }
            context->Begin(s.scope);context->End(s.a);
        }
        else
        {
            context->End(s.b);context->End(s.scope);s.waiting=true;
            current=(current+1)%8;
        }
    }
}
extern "C" {
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* api){unity=api;}
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload(){shutdown();unity=nullptr;}
    UnityRenderingEvent UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API GetTimestampEvent(){return mark;}
    double UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API LastGpuMilliseconds(){return last.load();}
}
